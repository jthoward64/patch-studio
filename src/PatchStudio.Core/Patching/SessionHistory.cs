// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A session's layers with undo, the frameworks they run with, and the Edits their actions replay to.</summary>
/// <remarks>Members are safe to call from any thread; changes take turns, and what they publish is read without waiting.</remarks>
internal sealed class SessionHistory
{
    private readonly Lock _lock = new();
    private readonly ProjectHistory _history;
    private readonly SessionRecords _records;
    private readonly ReplayEngine _replay;
    private readonly ModlistContext _modlist;

    /// <param name="project">The project as saved.</param>
    /// <param name="records">The session's records.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="frameworks">Opens the frameworks on the project's Edits by record.</param>
    /// <param name="undoLimit">The most steps kept for undo.</param>
    public SessionHistory(
        Project project, SessionRecords records, ModlistContext modlist, Func<Func<ILookup<FormKey, AppliedEdit>>, SessionFrameworks> frameworks, int undoLimit = ProjectHistory.DefaultLimit)
    {
        _history = new ProjectHistory(project, undoLimit);
        (_records, _replay, _modlist) = (records, new ReplayEngine(records.Known, modlist, records.Of), modlist);
        State = new SessionState(ReplayResult.None, 0, frameworks(() => State.Replay.EditsOn), project, [], CanUndo: false, CanRedo: false);
    }

    /// <summary>The replay and frameworks now; take it once and read only it.</summary>
    public SessionState State { get => Volatile.Read(ref field); private set => Volatile.Write(ref field, value); }

    /// <summary>Called by each change once its state is worked out, before it is published; for tests to hold a change there.</summary>
    internal Action? Publishing { get; set; }

    /// <summary>Replays the actions as loaded.</summary>
    public ReplayResult Start() => Change(() => { });

    /// <summary>Applies actions to the active layer as one undo step, the Traits panel's gestures as the rules they come to, taking records back out
    /// of that layer's own rules only.</summary>
    /// <exception cref="InvalidOperationException">The project has no active layer, or an action takes out or replaces a rule it does not hold.</exception>
    public ReplayResult Do(IReadOnlyList<ProjectAction> step, IProgress<ChangeProgress>? progress = null)
    {
        var log = Log.For("Project");
        if (log.IsEnabled(LogLevel.Information))
        {
            log.Doing(ActionText.Of(step));
        }
        return Change(
            () =>
            {
                var project = _history.Current;
                var layer = project.Active ?? throw new InvalidOperationException("The project has no layer to record into");
                IReadOnlyList<ProjectAction> With(IReadOnlyList<ProjectAction> resolved) => LayerEdits.Apply(project, layer.Id, resolved).Actions;
                var resolved = TraitGestures.Resolve(
                    step, layer.Rules, (soFar, only) => Trial(With(soFar), only), ChangeStages.Of(progress, ChangeStage.Resolving), (trait, records, soFar) => Given(trait, records, With(soFar)));
                _history.Do(LayerEdits.Apply(project, layer.Id, resolved));
            },
            progress);
    }

    /// <summary>Makes the project what the change leaves, as one undo step: a layer operation of <see cref="LayerOperations"/>, say.</summary>
    public ReplayResult Edit(Func<Project, Project> change, IProgress<ChangeProgress>? progress = null) => Change(() => _history.Do(change(_history.Current)), progress);

    /// <summary>Renames the project; not a step undo takes back.</summary>
    public ReplayResult Rename(string name) => Change(() => _history.Rename(name));

    public ReplayResult Undo(IProgress<ChangeProgress>? progress = null)
    {
        Log.For("Project").Undoing();
        return Change(_history.Undo, progress);
    }

    public ReplayResult Redo(IProgress<ChangeProgress>? progress = null)
    {
        Log.For("Project").Redoing();
        return Change(_history.Redo, progress);
    }

    // a change that fails anywhere leaves the history and the records the project creates as they were, and the replay to start again from nothing
    private ReplayResult Change(Action change, IProgress<ChangeProgress>? progress = null)
    {
        lock (_lock)
        {
            var mark = _history.Marked();
            SessionState state;
            try
            {
                change();
                state = Refresh(State, ChangeStages.Of(progress, ChangeStage.Replaying));
                Publishing?.Invoke();
            }
            catch
            {
                _history.Restore(mark);
                _records.Create(_history.Current.Actions);
                _replay.Forget();
                throw;
            }
            State = state;
            return state.Replay;
        }
    }

    // creates the records the actions create, resolves the records the actions since the last replay and the Edits name, then replays
    private SessionState Refresh(SessionState before, IProgress<double>? progress)
    {
        var started = Since.Now();
        var project = _history.Current;
        var actions = project.Actions;
        var frameworks = before.Frameworks;
        var (createProblems, recreated) = _records.Create(actions);
        _records.Resolve(actions.Skip(Shared(before.Actions, actions)).SelectMany(ActionTargets.Of));
        var replay = _replay.Apply(actions, frameworks.Patchers, recreated, progress).With(createProblems).With(project.Dismissals, before.Replay);
        _records.Resolve(replay.Changed ?? replay.EditsOn.Select(e => e.Key));
        Log.For("Replay").Replayed(actions.Count, replay.EditsOn.Count, replay.Changed?.Count ?? replay.EditsOn.Count, replay.Problems.Count, started);
        return new SessionState(replay, before.EditVersion + 1, frameworks, project, actions, _history.CanUndo, _history.CanRedo);
    }

    // how many actions lead both lists; the records those name were resolved for the first, as resolved records stay resolved
    private static int Shared(IReadOnlyList<ProjectAction> first, IReadOnlyList<ProjectAction> second)
    {
        var shared = 0;
        while (shared < first.Count && shared < second.Count && Same(first[shared], second[shared]))
        {
            shared++;
        }
        return shared;
    }

    // the same action, or the same rule added again
    private static bool Same(ProjectAction first, ProjectAction second) =>
        ReferenceEquals(first, second) || (first is AddRule a && second is AddRule b && ReferenceEquals(a.Rule, b.Rule));

    // replays actions not yet recorded, for some records only
    // the Trait's keywords the records carry once the actions apply, runtime frameworks' included
    private IReadOnlyList<(Contract.Edits.KeywordRef Keyword, FormKey Record)> Given(string trait, IReadOnlyList<FormKey> records, IReadOnlyList<ProjectAction> actions)
    {
        var state = State;
        if (state.Frameworks.Patchers.FindTrait(trait) is not { } found)
        {
            return [];
        }
        var replay = Trial(actions, records.ToHashSet());
        var runtime = state.Frameworks.Runtime;
        return
        [
            .. records.Select(_records.Known).OfType<Contract.IRecordContext>().SelectMany(record =>
            {
                var edits = runtime.Effects(record, runtime.Layers.Count, replay.EditsOn).Concat(replay.EditsOn[record.FormKey]);
                return TraitKeywords.Given(found, Contract.Edits.EffectiveContext.Of(record, edits.Select(e => e.Edit), _modlist)).Select(k => (k, record.FormKey));
            }),
        ];
    }

    internal ReplayResult Trial(IReadOnlyList<ProjectAction> actions, IReadOnlySet<FormKey> records)
    {
        _records.Resolve(records);
        return _replay.Trial(actions, State.Frameworks.Patchers, records);
    }
}
