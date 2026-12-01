// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A session's actions with undo, the frameworks they run with, and the Edits they replay to.</summary>
/// <remarks>Members are safe to call from any thread; changes take turns, and what they publish is read without waiting.</remarks>
internal sealed class SessionHistory
{
    private readonly Lock _lock = new();
    private readonly ActionHistory _history;
    private readonly SessionRecords _records;
    private readonly ReplayEngine _replay;
    private readonly ModlistContext _modlist;

    /// <param name="actions">The project's actions as saved.</param>
    /// <param name="records">The session's records.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="frameworks">Opens the frameworks, before the actions take any rule files in, on the project's Edits by record.</param>
    public SessionHistory(
        IEnumerable<ProjectAction> actions, SessionRecords records, ModlistContext modlist, Func<Func<ILookup<FormKey, AppliedEdit>>, SessionFrameworks> frameworks)
    {
        (_history, _records, _replay, _modlist) = (new ActionHistory(actions), records, new ReplayEngine(records.Known, modlist, records.Of), modlist);
        State = new SessionState(ReplayResult.None, 0, frameworks(() => State.Replay.EditsOn), [], CanUndo: false, CanRedo: false);
    }

    /// <summary>The replay and frameworks now; take it once and read only it.</summary>
    public SessionState State { get => Volatile.Read(ref field); private set => Volatile.Write(ref field, value); }

    /// <summary>Called by each change once its state is worked out, before it is published; for tests to hold a change there.</summary>
    internal Action? Publishing { get; set; }

    /// <summary>Changes whether the editor reads only plugins, replaying with the patchers that leaves.</summary>
    public void PluginsOnly(bool value)
    {
        Log.For("Project").ReadingPluginsOnly(value);
        Change(() => { }, null, () => State.Frameworks.WithPluginsOnly(value));
    }

    /// <summary>Replays the actions as loaded.</summary>
    public ReplayResult Start() => Change(() => { });

    /// <summary>Records actions as one undo step, the Traits panel's gestures as the rules they come to.</summary>
    public ReplayResult Do(IReadOnlyList<ProjectAction> step, IProgress<ChangeProgress>? progress = null)
    {
        var log = Log.For("Project");
        if (log.IsEnabled(LogLevel.Information))
        {
            log.Doing(ActionText.Of(step));
        }
        return Change(() => _history.Do(TraitGestures.Resolve(step, _history.Actions, State.Replay.Rules, Trial, ChangeStages.Of(progress, ChangeStage.Resolving), Given)), progress);
    }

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
    private ReplayResult Change(Action change, IProgress<ChangeProgress>? progress = null, Func<SessionFrameworks>? frameworks = null)
    {
        lock (_lock)
        {
            var mark = _history.Marked();
            SessionState state;
            try
            {
                change();
                state = Refresh(State, ChangeStages.Of(progress, ChangeStage.Replaying), frameworks?.Invoke());
                Publishing?.Invoke();
            }
            catch
            {
                _history.Restore(mark);
                _records.Create(_history.Actions);
                _replay.Forget();
                throw;
            }
            State = state;
            return state.Replay;
        }
    }

    // takes in the files the actions take in, creates the records they create, resolves the records the actions since the last replay and the Edits name, then replays;
    // other frameworks may make any record differ
    private SessionState Refresh(SessionState before, IProgress<double>? progress, SessionFrameworks? next = null)
    {
        var started = Since.Now();
        var actions = _history.Actions;
        var frameworks = (next ?? before.Frameworks).WithIgnored(actions.OfType<IgnoreRuleFiles>().SelectMany(i => i.Files).ToHashSet(StringComparer.OrdinalIgnoreCase));
        var (createProblems, recreated) = _records.Create(actions);
        _records.Resolve(actions.Skip(Shared(before.Actions, actions)).SelectMany(ActionTargets.Of));
        var replay = _replay.Apply(actions, frameworks.Patchers, recreated, progress).With(createProblems);
        if (!ReferenceEquals(frameworks, before.Frameworks))
        {
            replay = replay.Everywhere();
        }
        _records.Resolve(replay.Changed ?? replay.EditsOn.Select(e => e.Key));
        Log.For("Replay").Replayed(actions.Count, replay.EditsOn.Count, replay.Changed?.Count ?? replay.EditsOn.Count, replay.Problems.Count, started);
        return new SessionState(replay, before.EditVersion + 1, frameworks, actions, _history.CanUndo, _history.CanRedo);
    }

    // how many actions lead both lists; the records those name were resolved for the first, as resolved records stay resolved
    private static int Shared(IReadOnlyList<ProjectAction> first, IReadOnlyList<ProjectAction> second)
    {
        var shared = 0;
        while (shared < first.Count && shared < second.Count && ReferenceEquals(first[shared], second[shared]))
        {
            shared++;
        }
        return shared;
    }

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

    private ReplayResult Trial(IReadOnlyList<ProjectAction> actions, IReadOnlySet<FormKey> records)
    {
        _records.Resolve(records);
        return _replay.Trial(actions, State.Frameworks.Patchers, records);
    }
}
