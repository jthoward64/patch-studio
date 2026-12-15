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
    // every writer, the built-in ones first
    private readonly Func<IReadOnlyList<Contract.IWriter>> _writers;
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<SessionState, IReadOnlyList<Contract.Problem>> _layerProblems = [];
    // counts the rebuilds of the frameworks started; only the latest publishes
    private long _rebuild;
    // cancels the latest rebuild once it runs; called and cleared only under the lock
    private Action? _cancelRebuild;
    private Task _rebuilt = Task.CompletedTask;

    /// <param name="project">The project as saved.</param>
    /// <param name="records">The session's records.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="frameworks">Opens the frameworks on the project's Edits by record.</param>
    /// <param name="undoLimit">The most steps kept for undo.</param>
    /// <param name="writers">Every writer, the built-in ones first, which decide what a layer of their target can hold.</param>
    public SessionHistory(
        Project project, SessionRecords records, ModlistContext modlist, Func<Func<ILookup<FormKey, AppliedEdit>>, SessionFrameworks> frameworks, int undoLimit = ProjectHistory.DefaultLimit,
        Func<IReadOnlyList<Contract.IWriter>>? writers = null)
    {
        _writers = writers ?? (() => [.. State.Frameworks.Patchers.Writers]);
        _history = new ProjectHistory(project, undoLimit);
        (_records, _replay, _modlist) = (records, new ReplayEngine(records.Known, modlist, records.Of), modlist);
        State = new SessionState(ReplayResult.None, 0, frameworks(() => State.Replay.EditsOn), project, [], CanUndo: false, CanRedo: false);
    }

    /// <summary>The replay and frameworks now; take it once and read only it.</summary>
    public SessionState State { get => Volatile.Read(ref field); private set => Volatile.Write(ref field, value); }

    /// <summary>Called by each change once its state is worked out, before it is published; for tests to hold a change there.</summary>
    internal Action? Publishing { get; set; }

    /// <summary>Called by each rebuild of the frameworks once they read the layers, before it publishes; for tests to hold one there.</summary>
    internal Action? Rebuilding { get; set; }

    /// <summary>Raised on a worker thread once the frameworks read the framework layers as the latest change left them.</summary>
    public event EventHandler? Rebuilt;

    /// <summary>Completes once no rebuild of the frameworks is running.</summary>
    public async Task Settled()
    {
        while (Volatile.Read(ref _rebuilt) is var running && !running.IsCompleted)
        {
            await running.ConfigureAwait(false);
        }
    }

    /// <summary>Replays the actions as loaded.</summary>
    public ReplayResult Start() => Change(() => { });

    /// <summary>Applies actions to the active layer as one undo step, the Traits panel's gestures as the rules they come to, taking records back out
    /// of that layer's own rules only.</summary>
    /// <exception cref="InvalidOperationException">The project has no active layer, or an action takes out or replaces a rule it does not hold.</exception>
    /// <exception cref="InexpressibleStepException">The active layer's writer cannot express what the step makes there, or the active layer is
    /// generated.</exception>
    public ReplayResult Do(IReadOnlyList<ProjectAction> step, IProgress<ChangeProgress>? progress = null)
    {
        RulesLayer? layer = null;
        var before = State.Replay;
        var log = Log.For("Project");
        if (log.IsEnabled(LogLevel.Information))
        {
            log.Doing(ActionText.Of(step));
        }
        return Change(
            () =>
            {
                var project = _history.Current;
                var active = layer = project.Active ?? throw new InvalidOperationException("The project has no layer to record into");
                if (active.Run is not null && step.Any(a => a is not (SetFlag or DismissSuggestion or MaskEdits)))
                {
                    throw new InexpressibleStepException(active.Id, [], false, [active.Target]) { Generated = true };
                }
                IReadOnlyList<ProjectAction> With(IReadOnlyList<ProjectAction> resolved) => LayerEdits.Apply(project, active.Id, resolved).Actions;
                var resolved = TraitGestures.Resolve(
                    step, active.Rules, (soFar, only) => Trial(With(soFar), only), ChangeStages.Of(progress, ChangeStage.Resolving), (trait, records, soFar) => Given(trait, records, With(soFar)));
                _history.Do(LayerEdits.Apply(project, active.Id, resolved));
            },
            progress,
            state => Refuse(layer!, before, state));
    }

    /// <summary>Puts what a run gave into a new generated layer of the target, placed as <see cref="LayerOperations.Add"/> places it and made
    /// active, the Traits panel's gestures among the actions resolved into its rules; one undo step, which takes the layer away.</summary>
    /// <param name="id">The new layer's ID.</param>
    /// <param name="name">The new layer's name.</param>
    /// <param name="target">The new layer's target.</param>
    /// <param name="run">What made it.</param>
    /// <param name="step">What the run gave, as actions.</param>
    /// <param name="progress">Told how far the change is.</param>
    /// <exception cref="InexpressibleStepException">With <see cref="InexpressibleStepException.NewLayer"/>: the target's writer cannot express what
    /// the run makes; its targets are those that can.</exception>
    /// <param name="carried">The records the layer stores, whose fields its carried Edits copy.</param>
    public ReplayResult Generate(
        string id, string name, string target, LayerRun run, IReadOnlyList<ProjectAction> step, IProgress<ChangeProgress>? progress = null,
        IReadOnlyList<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter>? carried = null)
    {
        step = Carrying(step, id);
        var made = new RulesLayer(id, name, target);
        var before = State.Replay;
        return Change(
            () =>
            {
                var project = LayerOperations.Add(_history.Current, made);
                IReadOnlyList<ProjectAction> With(IReadOnlyList<ProjectAction> resolved) => LayerEdits.Apply(project, id, resolved).Actions;
                var resolved = TraitGestures.Resolve(
                    step, [], (soFar, only) => Trial(With(soFar), only), ChangeStages.Of(progress, ChangeStage.Resolving), (trait, records, soFar) => Given(trait, records, With(soFar)));
                var filled = LayerEdits.Apply(project, id, resolved);
                _history.Do(filled with { Layers = [.. filled.Layers.Select(l => l.Id == id ? l with { Run = run, Carried = carried ?? [] } : l)] });
            },
            progress,
            state =>
            {
                try
                {
                    Refuse(made, before, state);
                }
                catch (InexpressibleStepException refused)
                {
                    throw new InexpressibleStepException(refused.Layer, refused.Edits, refused.Creates, refused.Targets) { NewLayer = true };
                }
            });
    }

    /// <summary>Runs a generated layer again in place as one undo step, the run's actions resolved into it as <see cref="Generate"/> does.</summary>
    /// <param name="id">The layer's ID.</param>
    /// <param name="run">The new run.</param>
    /// <param name="step">What it gave, as actions.</param>
    /// <param name="only">The records run again, the layer's other rules kept for the rest; null to replace all its content.</param>
    /// <param name="progress">Told how far the change is.</param>
    /// <param name="carried">The records the run stores; with <paramref name="only"/>, those of the records run again, the others kept.</param>
    public ReplayResult Rerun(
        string id, LayerRun run, IReadOnlyList<ProjectAction> step, IReadOnlySet<FormKey>? only, IProgress<ChangeProgress>? progress = null,
        IReadOnlyList<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter>? carried = null) =>
        Change(
            () =>
            {
                var current = _history.Current;
                var old = current.Layers.First(l => l.Id == id);
                if (only is not null && old.Run is { } before)
                {
                    run = run with { Inputs = before.Inputs.With(run.Inputs, only) };
                }
                var kept = only switch
                {
                    null => [],
                    { Count: 0 } => old.Rules,
                    _ => [.. old.Rules.Select(r => r with { Filter = new Contract.Rules.AllOf([r.Filter, new Contract.Rules.Negated(FormSets.Filter([.. only]))]) })],
                };
                var project = LayerOperations.Rerun(current, id, kept, only is null ? [] : old.Created, run) is var emptied
                    ? emptied with { Layers = [.. emptied.Layers.Select(l => l.Id == id ? l with { Run = null } : l)] }
                    : current;
                IReadOnlyList<ProjectAction> With(IReadOnlyList<ProjectAction> resolved) => LayerEdits.Apply(project, id, resolved).Actions;
                var resolved = TraitGestures.Resolve(
                    Carrying(step, id), kept, (soFar, records) => Trial(With(soFar), records), ChangeStages.Of(progress, ChangeStage.Resolving), (trait, records, soFar) => Given(trait, records, With(soFar)));
                var filled = LayerEdits.Apply(project, id, resolved);
                var stored = only is null ? carried ?? [] : [.. old.Carried.Where(r => !only.Contains(r.FormKey)), .. carried ?? []];
                _history.Do(filled with { Layers = [.. filled.Layers.Select(l => l.Id == id ? l with { Run = run, Carried = stored } : l)] });
            },
            progress);

    // the step with each carried field naming no layer naming this one
    private static IReadOnlyList<ProjectAction> Carrying(IReadOnlyList<ProjectAction> step, string layer) =>
    [
        .. step.Select(a => a is AddRule { Rule: var rule } add && rule.Changes.Any(c => c is Contract.Edits.CarryField { Layer: "" })
            ? add with { Rule = rule with { Changes = [.. rule.Changes.Select(c => c is Contract.Edits.CarryField { Layer: "" } carry ? carry with { Layer = layer } : c)] } }
            : a),
    ];

    // what the change makes in the layer that its writer cannot express, Edits the layer already made aside
    private void Refuse(RulesLayer layer, ReplayResult before, SessionState state)
    {
        var after = state.Project.Layers.First(l => l.Id == layer.Id);
        var added = after.Rules.Except(layer.Rules, ReferenceEqualityComparer.Instance).ToHashSet(ReferenceEqualityComparer.Instance);
        var creates = after.Created.Except(layer.Created).Any();
        if (added.Count == 0 && !creates)
        {
            return;
        }
        var made = added.Count == 0
            ? []
            : state.Replay.All.Where(e => e.Origin.Own() is { } own && added.Contains(own.Rule) && !before.AllOn[e.Edit.Target].Any(b => b.Edit == e.Edit)).Select(e => e.Edit).Distinct().ToList();
        var writers = _writers();
        bool HoldsAll(Contract.IWriter writer, IEnumerable<Contract.Edits.Edit> edits) => (!creates || writer.Info.CreatesRecords) && edits.All(e => Holds(writer, e));
        var own = writers.FirstOrDefault(w => w.Info.Id == layer.Target);
        var refused = own is null ? made : [.. made.Where(e => !Holds(own, e))];
        var refusesCreating = creates && own is not { Info.CreatesRecords: true };
        if (refused.Count > 0 || refusesCreating)
        {
            throw new InexpressibleStepException(layer.Id, refused, refusesCreating, [.. writers.Where(w => w.Info.Id != layer.Target && HoldsAll(w, made)).Select(w => w.Info.Id)]);
        }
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
    /// <summary>Gives the layers another target as one undo step, what it cannot express moved into a layer of a target that can.</summary>
    /// <param name="layers">The layers' IDs.</param>
    /// <param name="target">The new target's writer ID.</param>
    /// <exception cref="ProblemException">With <see cref="GeneratedKeepsType"/>: a generated layer would have content moved out of it.</exception>
    public ReplayResult Retype(IReadOnlyCollection<string> layers, string target) => Change(() =>
    {
        var project = _history.Current;
        var writers = _writers();
        var retyped = LayerRetype.Retype(project, layers, target, LayerContent.EditsByLayer(project, State.Replay), writers, Holds);
        var moved = retyped.Layers.Count > project.Layers.Count;
        if (moved && project.Layers.FirstOrDefault(l => layers.Contains(l.Id) && l.Run is not null) is { } generated)
        {
            throw new ProblemException(new GeneratedKeepsType(generated.Name, writers.FirstOrDefault(w => w.Info.Id == target)?.Info ?? new Contract.WriterInfo(target, target)));
        }
        _history.Do(retyped);
    });

    /// <summary>What retyping the layers would move out of them: how many rules and created records, and the target of the layer they would
    /// move into; nothing when the new target holds it all.</summary>
    public (int Rules, int Records, string? Into) RetypeMoves(IReadOnlyCollection<string> layers, string target)
    {
        var state = State;
        var project = state.Project;
        var retyped = LayerRetype.Retype(project, layers, target, LayerContent.EditsByLayer(project, state.Replay), _writers(), Holds);
        var made = retyped.Layers.Where(l => !project.Layers.Any(o => o.Id == l.Id)).ToList();
        return (made.Sum(l => l.Rules.Count), made.Sum(l => l.Created.Count), made.FirstOrDefault()?.Target);
    }

    /// <summary>Each enabled layer whose writer cannot express all it makes, now; the export leaves those Edits out.</summary>
    public IReadOnlyList<Contract.Problem> LayerProblems(SessionState state) => _layerProblems.GetValue(state, s =>
    {
        var writers = _writers();
        var edits = LayerContent.EditsByLayer(s.Project, s.Replay);
        return
        [
            .. s.Project.Enabled.Where(l => l.Run?.Generator == "import:rules").Select(l => (Layer: l, Files: StillInstalled(l)))
                .Where(l => l.Files.Count > 0)
                .Select(l => new OriginalsStillActive(l.Layer.Name, l.Files, edits[l.Layer.Id].Select(e => e.Edit.Target).Distinct().Count())),
            .. s.Project.Enabled.Select(l => (Layer: l, Writer: writers.FirstOrDefault(w => w.Info.Id == l.Target)))
                .Select(l => (l.Layer, Edits: edits[l.Layer.Id].Select(e => e.Edit).Distinct().Where(e => l.Writer is null || !Holds(l.Writer, e)).ToList()))
                .Where(l => l.Edits.Count > 0)
                .Select(l => new LayerCannotExpress(l.Layer.Name, writers.FirstOrDefault(w => w.Info.Id == l.Layer.Target)?.Info ?? new Contract.WriterInfo(l.Layer.Target, l.Layer.Target), l.Edits)),
        ];
    });

    // the files a rule-file import took in that the modlist still installs
    private List<string> StillInstalled(RulesLayer layer) =>
        layer.Run?.Settings.GetValueOrDefault("files") is IReadOnlyList<Contract.TableRow> files
            ? [.. files.Select(f => f.Cells[0]).Where(_modlist.FileExists)]
            : [];

    // whether the writer can express the Edit on its record
    private bool Holds(Contract.IWriter writer, Contract.Edits.Edit edit) =>
        _records.Known(edit.Target) is { } record && Untrusted.Holds(static (w, p) => w.CanExpress(p.Edit, p.Record), writer, (Edit: edit, Record: record));

    // check: refuses the state the change leaves by throwing, before it is published
    private ReplayResult Change(Action change, IProgress<ChangeProgress>? progress = null, Action<SessionState>? check = null)
    {
        lock (_lock)
        {
            var mark = _history.Marked();
            SessionState state;
            try
            {
                change();
                state = Refresh(State, ChangeStages.Of(progress, ChangeStage.Replaying));
                check?.Invoke(state);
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
            Rebuild(state);
            return state.Replay;
        }
    }

    // writes the framework layers and reads them again off the lock when the change left them otherwise; the caller holds the lock
    private void Rebuild(SessionState state)
    {
        var rebuild = ++_rebuild;
        _cancelRebuild?.Invoke();
        _cancelRebuild = null;
        if (state.Frameworks.Layers.Edits.Count == 0 && state.Project.Enabled.All(l => l.Framework is null))
        {
            return;
        }
        var written = state.Replay.Written;
        if (state.Frameworks.Layers.WrittenFrom(written))
        {
            return;
        }
        State = state with { FrameworksPending = true };
        Volatile.Write(ref _rebuilt, Task.Run(() =>
        {
            var started = Since.Now();
            using var rebuilding = new CancellationTokenSource();
            lock (_lock)
            {
                if (_rebuild != rebuild)
                {
                    return;
                }
                _cancelRebuild = rebuilding.Cancel;
            }
            try
            {
                var layers = FrameworkLayers.Write(
                    state.Replay, state.Project, state.Frameworks.Patchers.Writers, _records.KnownRecords(), _records.Of, _modlist, rebuilding.Token);
                var frameworks = state.Frameworks.With(layers, rebuilding.Token);
                Rebuilding?.Invoke();
                lock (_lock)
                {
                    if (_rebuild != rebuild)
                    {
                        return;
                    }
                    State = State with { Frameworks = frameworks, FrameworksPending = false, EditVersion = State.EditVersion + 1 };
                }
                Log.For("Replay").FrameworksRebuilt(written.Count, started);
                Rebuilt?.Invoke(this, EventArgs.Empty);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                lock (_lock)
                {
                    if (_rebuild == rebuild)
                    {
                        _cancelRebuild = null;
                    }
                }
            }
        }, CancellationToken.None));
    }

    // creates the records the actions create, resolves the records the actions since the last replay and the Edits name, then replays
    private SessionState Refresh(SessionState before, IProgress<double>? progress)
    {
        var started = Since.Now();
        var project = _history.Current;
        var actions = project.Actions;
        var frameworks = before.Frameworks;
        if (frameworks.PluginsOnly != project.PluginsOnly)
        {
            frameworks = frameworks.Reading(project.PluginsOnly);
            _replay.Forget();
        }
        var (createProblems, recreated) = _records.Create(actions);
        _records.Resolve(actions.Skip(Shared(before.Actions, actions)).SelectMany(ActionTargets.Of));
        var replay = _replay.Apply(actions, frameworks.Patchers, recreated, progress, LayerMasks.Of(project)).With(createProblems).With(project.Dismissals, before.Replay);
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
        var (runtime, layers) = (state.Frameworks.Runtime, state.Frameworks.Layers);
        var written = replay.Written.ToLookup(w => w.Edit.Edit.Target, w => w.Edit);
        return
        [
            .. records.Select(_records.Known).OfType<Contract.IRecordContext>().SelectMany(record =>
            {
                // the framework layers as the actions leave them, not as the frameworks last read them
                var edits = replay.EditsOn[record.FormKey].Concat(runtime.Effects(record, runtime.Layers.Count, replay.EditsOn).Where(e => !layers.Wrote(e.Origin)))
                    .Concat(written[record.FormKey]);
                return TraitKeywords.Given(found, Contract.Edits.EffectiveContext.Of(record, edits.Select(e => e.Edit), _modlist)).Select(k => (k, record.FormKey));
            }),
        ];
    }

    /// <summary>The mask entries of the layer that leave nothing out now: the layer's rules give nothing they name.</summary>
    public IReadOnlyList<MaskEntry> UnusedMask(string layer)
    {
        var state = State;
        if (state.Project.Layers.FirstOrDefault(l => l.Id == layer) is not { Mask.Count: > 0 } masked)
        {
            return [];
        }
        var bare = state.Project with { Layers = [.. state.Project.Layers.Select(l => l.Id == layer ? l with { Mask = [] } : l)] };
        var records = masked.Mask.Select(m => m.Record).ToHashSet();
        _records.Resolve(records);
        var trial = _replay.Trial(bare.Actions, state.Frameworks.Patchers, records, LayerMasks.Of(bare));
        var own = masked.Rules.ToHashSet(ReferenceEqualityComparer.Instance);
        var given = trial.All.Where(e => e.Origin.Own() is { } o && own.Contains(o.Rule)).ToLookup(e => e.Edit.Target);
        var traits = masked.Rules.SelectMany(r => r.Changes.OfType<Contract.Edits.HasTrait>()).Select(t => t.Trait).ToHashSet(StringComparer.Ordinal);
        bool Used(MaskEntry entry) => entry.Part is not { } part
            ? given[entry.Record].Any() || (trial.Traits.GetValueOrDefault(entry.Record)?.Keys.Any(traits.Contains) ?? false)
            : given[entry.Record].Any(e => Contract.Edits.ChangeParts.Of(e.Edit.Change) == part)
              || (part.Kind == Contract.Edits.ChangePartKind.Trait && (trial.Traits.GetValueOrDefault(entry.Record)?.ContainsKey((string)part.Key!) ?? false));
        return [.. masked.Mask.Where(m => !Used(m))];
    }

    internal ReplayResult Trial(IReadOnlyList<ProjectAction> actions, IReadOnlySet<FormKey> records)
    {
        _records.Resolve(records);
        return _replay.Trial(actions, State.Frameworks.Patchers, records);
    }
}
