// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A session's layers with undo, the frameworks they run with, and the Edits their actions replay to.</summary>
/// <remarks>Members are safe to call from any thread; changes take turns, and what they publish is read without waiting.</remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "Close lets go of the files, and a session never closed leaves them to the process's end")]
internal sealed class SessionHistory
{
    private readonly Lock _lock = new();
    private readonly ProjectHistory _history;
    // the files of every layer the history can give
    private readonly LayerHolds _files = new();
    private readonly SessionRecords _records;
    private readonly ReplayEngine _replay;
    private readonly ModlistContext _modlist;
    private readonly Func<LayerRun, ILayerTool?>? _tools;
    // every writer, the built-in ones first
    private readonly Func<IReadOnlyList<Contract.IWriter>> _writers;
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<SessionState, IReadOnlyList<(string Layer, Contract.Problem Problem)>> _layerProblems = [];
    // by the layers kept, one per replay
    // each replay's predecessor, which its Changed is relative to
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<ReplayResult, ReplayResult> _previous = [];
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<ReplayResult, InexpressibleEdits> _inexpressible = [];
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<ReplayResult, System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<LayersBelow>>> _below = [];
    // counts the rebuilds of the frameworks started; only the latest publishes
    private long _rebuild;
    // cancels the latest rebuild once it runs; called and cleared only under the lock
    private Action? _cancelRebuild;
    private Task _rebuilt = Task.CompletedTask;
    // what took the history over, which alone changes it from then on; under the lock
    private SessionHistory? _next;

    /// <param name="from">The project with its steps, none for one as saved.</param>
    /// <param name="records">The session's records.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="frameworks">Opens the frameworks on the project's Edits by record.</param>
    /// <param name="undoLimit">The most steps kept for undo.</param>
    /// <param name="writers">Every writer, the built-in ones first, which decide what a layer of their target can hold.</param>
    /// <param name="tools">What the host knows of the program that made a layer.</param>
    public SessionHistory(
        ProjectHistory.HistoryMark from, SessionRecords records, ModlistContext modlist, Func<Func<ILookup<FormKey, AppliedEdit>>, SessionFrameworks> frameworks, int undoLimit = ProjectHistory.DefaultLimit,
        Func<IReadOnlyList<Contract.IWriter>>? writers = null, Func<LayerRun, ILayerTool?>? tools = null)
    {
        _tools = tools;
        _writers = writers ?? (() => [.. State.Frameworks.Patchers.Writers]);
        _history = new ProjectHistory(from.Current, undoLimit);
        _history.Restore(from);
        _files.Keep(_history.Layers);
        (_records, _modlist) = (records, modlist);
        _replay = NewEngine();
        State = new SessionState(ReplayResult.None, 0, frameworks(() => State.Replay.EditsOn), from.Current, _history.ActiveLayer, [], CanUndo: false, CanRedo: false);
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

    /// <summary>Lets go of the layers' files, which go with it unless a project folder has them or something else holds them.</summary>
    public void Close() => _files.Dispose();

    /// <summary>The project with its steps as they stand.</summary>
    public ProjectHistory.HistoryMark Marked()
    {
        lock (_lock)
        {
            return _history.Marked();
        }
    }

    /// <summary>Gives the history over to one made from it, with what changed since, and takes no change after; a failure leaves both as they were.</summary>
    /// <param name="next">The history made from <see cref="Marked"/>.</param>
    public void HandOver(SessionHistory next)
    {
        lock (_lock)
        {
            Open();
            next.Follow(_history.Marked(), State.EditVersion);
            _next = next;
            _rebuild++;
            _cancelRebuild?.Invoke();
            _cancelRebuild = null;
        }
    }

    // the history made the one given where it differs, and the count of changes carried on from the one it comes from
    private void Follow(ProjectHistory.HistoryMark mark, long version)
    {
        lock (_lock)
        {
            if (!_history.Marked().SameAs(mark))
            {
                Change(() => _history.Restore(mark));
            }
            State = State with { EditVersion = Math.Max(State.EditVersion, version) + 1 };
        }
    }

    // the caller holds the lock
    private void Open()
    {
        if (_next is not null)
        {
            throw new InvalidOperationException("The project moved to the modlist read again; this session takes no more changes");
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
                var active = layer = project.Layers.FirstOrDefault(l => l.Id == _history.ActiveLayer) ?? throw new InvalidOperationException("The project has no layer to record into");
                if (!active.TakesEdits && step.Any(a => a is not (SetFlag or DismissSuggestion or MaskEdits)))
                {
                    throw new InexpressibleStepException(active.Id, [], false, [active.Target]) { Generated = true };
                }
                IReadOnlyList<ProjectAction> With(IReadOnlyList<ProjectAction> resolved) => LayerEdits.Apply(project, active.Id, resolved).Actions(State.Frameworks.Order);
                var resolved = TraitGestures.Resolve(
                    step, active.Rules, (soFar, only) => Trial(With(soFar), only), ChangeStages.Of(progress, ChangeStage.Resolving), (trait, records, soFar) => Given(trait, records, With(soFar)));
                _history.Do(LayerEdits.Apply(project, active.Id, resolved));
            },
            progress,
            state => Refuse(layer!, before, state));
    }

    /// <summary>Puts what runs gave into new generated layers of their targets, each placed as <see cref="LayerOperations.Add"/> places it and made
    /// active in turn, the Traits panel's gestures among the actions resolved into its rules; one undo step, which takes the layers away.</summary>
    /// <param name="steps">Each new layer's ID with what made it.</param>
    /// <param name="progress">Told how far the change is.</param>
    /// <exception cref="InexpressibleStepException">With <see cref="InexpressibleStepException.NewLayer"/>: a target's writer cannot express what
    /// its run makes; its targets are those that can.</exception>
    public ReplayResult Generate(IReadOnlyList<(string Id, GeneratedStep Step)> steps, IProgress<ChangeProgress>? progress = null)
    {
        var before = State.Replay;
        return Change(
            () =>
            {
                var (project, active) = (_history.Current, _history.ActiveLayer);
                foreach (var (id, step) in steps)
                {
                    var into = LayerOperations.Add(project, new RulesLayer(id, step.Name, step.Target), active);
                    active = id;
                    IReadOnlyList<ProjectAction> With(IReadOnlyList<ProjectAction> resolved) => LayerEdits.Apply(into, id, resolved).Actions(State.Frameworks.Order);
                    var resolved = TraitGestures.Resolve(
                        step.Actions, [], (soFar, only) => Trial(With(soFar), only), ChangeStages.Of(progress, ChangeStage.Resolving), (trait, records, soFar) => Given(trait, records, With(soFar)));
                    var filled = LayerEdits.Apply(into, id, resolved);
                    project = filled with { Layers = [.. filled.Layers.Select(l => l.Id == id ? Filled(l with { Run = LayerSettings.Stamped(l, step.Run) }, step) : l)] };
                }
                _history.Do(project);
                if (active is not null)
                {
                    _history.Activate(active);
                }
            },
            progress,
            state =>
            {
                foreach (var (id, step) in steps)
                {
                    try
                    {
                        Refuse(new RulesLayer(id, step.Name, step.Target), before, state);
                    }
                    catch (InexpressibleStepException refused)
                    {
                        throw new InexpressibleStepException(refused.Layer, refused.Edits, refused.Creates, refused.Targets) { NewLayer = true };
                    }
                }
            });
    }

    /// <summary>Runs a generated layer again in place as one undo step: the run's actions, resolved as <see cref="Generate"/> resolves them, replace
    /// its content.</summary>
    /// <param name="id">The layer's ID.</param>
    /// <param name="step">What the run gave; its name and target are the layer's.</param>
    /// <param name="progress">Told how far the change is.</param>
    /// <exception cref="ProblemException">With <see cref="LayerCannotExpress"/>: the layer's writer cannot express what the run gives.</exception>
    public ReplayResult Rerun(string id, GeneratedStep step, IProgress<ChangeProgress>? progress = null)
    {
        var before = State.Replay;
        RulesLayer? emptied = null;
        return Change(
            () =>
            {
                var project = LayerOperations.Rerun(_history.Current, id, [], [], step.Run);
                emptied = project.Layers.First(l => l.Id == id);
                IReadOnlyList<ProjectAction> With(IReadOnlyList<ProjectAction> resolved) => LayerEdits.Apply(project, id, resolved).Actions(State.Frameworks.Order);
                var resolved = TraitGestures.Resolve(
                    step.Actions, [], (soFar, records) => Trial(With(soFar), records), ChangeStages.Of(progress, ChangeStage.Resolving), (trait, records, soFar) => Given(trait, records, With(soFar)));
                var filled = LayerEdits.Apply(project, id, resolved);
                var was = _history.Current.Layers.First(l => l.Id == id).Rules;
                _history.Do(filled with
                {
                    Layers = [.. filled.Layers.Select(l => l.Id == id && Filled(l, step) is var made ? made with { Rules = Reused(was, made.Rules) } : l)],
                });
            },
            progress,
            state =>
            {
                var layer = emptied!;
                try
                {
                    Refuse(layer, before, state);
                }
                catch (InexpressibleStepException refused)
                {
                    var writer = _writers().FirstOrDefault(w => w.Info.Id == layer.Target)?.Info ?? new Contract.WriterInfo(layer.Target, layer.Target);
                    throw new ProblemException(new LayerCannotExpress(layer.Name, writer, refused.Edits), refused);
                }
            });
    }

    // the layer holding what the run gave besides rules
    private static RulesLayer Filled(RulesLayer layer, GeneratedStep step) =>
        CarriedValues.Named(layer with { Carried = step.Carried, Files = step.Files, State = step.State });

    // the rules, each holding what one of the old held taking that one's place, so a record whose rules are unchanged keeps its replay
    private static List<Contract.Rules.Rule> Reused(IReadOnlyList<Contract.Rules.Rule> old, IReadOnlyList<Contract.Rules.Rule> rules)
    {
        var byContent = new Dictionary<Contract.Rules.Rule, Queue<Contract.Rules.Rule>>(RuleContent.Instance);
        foreach (var rule in old)
        {
            if (!byContent.TryGetValue(rule, out var same))
            {
                byContent[rule] = same = [];
            }
            same.Enqueue(rule);
        }
        return [.. rules.Select(r => byContent.TryGetValue(r, out var same) && same.Count > 0 ? same.Dequeue() : r)];
    }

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
            : Touched(state.Replay)
                .Where(e => e.Origin.Own() is { } own && own.Layer == layer.Id && added.Contains(own.Rule)
                    && !before.AllOn[e.Edit.Target].Any(b => b.Edit == e.Edit && b.Origin.Own()?.Layer == layer.Id))
                .Select(e => e.Edit).Distinct().ToList();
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

    // the Edits on the records the change touched, by the order of their own outcomes; every Edit when it may have touched any
    private static IEnumerable<AppliedEdit> Touched(ReplayResult replay)
    {
        if (replay.Changed is not { } changed)
        {
            return replay.All;
        }
        var outcomes = replay.State.Outcomes;
        return changed.Where(outcomes.ContainsKey).OrderBy(k => outcomes[k].Order, RecordOrder.By(replay.Positions))
            .Concat(changed.Where(k => !outcomes.ContainsKey(k)))
            .SelectMany(k => replay.AllOn[k]);
    }

    /// <summary>Makes the project what the change leaves, as one undo step: a layer operation of <see cref="LayerOperations"/>, say.</summary>
    public ReplayResult Edit(Func<Project, Project> change, IProgress<ChangeProgress>? progress = null) => Change(() => _history.Do(change(_history.Current)), progress);

    /// <summary>Adds a layer as <see cref="LayerOperations.Add"/> places it and makes it active; undoing the step takes the layer away.</summary>
    /// <param name="make">Makes the layer with the ID it is given.</param>
    /// <param name="progress">Told how far the change is.</param>
    public ReplayResult AddLayer(Func<string, RulesLayer> make, IProgress<ChangeProgress>? progress = null) => Change(
        () =>
        {
            var layer = make(LayerOperations.NewId(_history.Current));
            _history.Do(LayerOperations.Add(_history.Current, layer, _history.ActiveLayer));
            _history.Activate(layer.Id);
        },
        progress);

    /// <summary>Makes the layer the one edits go into; not a step undo takes back.</summary>
    public ReplayResult Activate(string layer, IProgress<ChangeProgress>? progress = null) => Change(() => _history.Activate(layer), progress);

    /// <summary>Changes the project's IDs or last export; not a step undo takes back.</summary>
    public void Keep(Func<Project, Project> change)
    {
        SessionHistory? next;
        lock (_lock)
        {
            next = _next;
            if (next is null)
            {
                _history.Keep(change);
                State = State with { Project = _history.Current };
            }
        }
        if (next is not null)
        {
            next.Keep(change);
            return;
        }
        Kept?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Raised once <see cref="Keep"/> changed the project.</summary>
    public event EventHandler? Kept;

    /// <summary>Renames the project; not a step undo takes back.</summary>
    public ReplayResult Rename(string name) => Change(() => _history.Rename(name));

    public ReplayResult Undo(IProgress<ChangeProgress>? progress = null)
    {
        Log.For("Project").Undoing();
        return Change(_history.Undo, progress);
    }

    /// <summary>The latest step done, for <see cref="UndoStep"/>; null when there is none.</summary>
    public object? LatestStep
    {
        get
        {
            lock (_lock)
            {
                return _history.Latest;
            }
        }
    }

    /// <summary>Makes the steps done since the one given one undo step; the project stays as it is.</summary>
    /// <param name="since">A step <see cref="LatestStep"/> gave; null for every step done.</param>
    public void Join(object? since)
    {
        lock (_lock)
        {
            Open();
            _history.Join(since);
            _files.Keep(_history.Layers);
        }
    }

    /// <summary>Undoes the step while it is still the latest done; otherwise changes nothing.</summary>
    /// <param name="step">A step <see cref="LatestStep"/> gave.</param>
    /// <param name="progress">Told how far the change is.</param>
    /// <returns>Whether the step was undone.</returns>
    public bool UndoStep(object step, IProgress<ChangeProgress>? progress = null)
    {
        var undone = false;
        Change(
            () =>
            {
                if (ReferenceEquals(_history.Latest, step))
                {
                    Log.For("Project").Undoing();
                    _history.Undo();
                    undone = true;
                }
            },
            progress);
        return undone;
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
        var retyped = LayerRetype.Retype(project, layers, target, EditsOf(State, layers), writers, Holds);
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
        var retyped = LayerRetype.Retype(project, layers, target, EditsOf(state, layers), _writers(), Holds);
        var made = retyped.Layers.Where(l => !project.Layers.Any(o => o.Id == l.Id)).ToList();
        return (made.Sum(l => l.Rules.Count), made.Sum(l => l.Created.Count), made.FirstOrDefault()?.Target);
    }

    // the Edits by layer, those switched off among the layers replayed as if enabled
    private ILookup<string, AppliedEdit> EditsOf(SessionState state, IReadOnlyCollection<string> layers)
    {
        var order = state.Frameworks.Order;
        var enabled = state.Project.Enabled(order).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        if (layers.All(enabled.Contains))
        {
            return state.Replay.ByLayer;
        }
        var project = layers.Aggregate(state.Project, (p, l) => LayerOperations.SetEnabled(p, l, enabled: true));
        var actions = project.Actions(order);
        _records.Resolve(actions.SelectMany(ActionTargets.Of));
        var replay = NewEngine().Apply(actions, state.Frameworks.Patchers, [], masks: LayerMasks.Of(project));
        _records.Resolve(replay.All.Select(e => e.Edit.Target));
        return replay.ByLayer;
    }

    private ReplayEngine NewEngine() => new(_records.Known, _modlist, _records.Of, f => _records.Resolved(f)?.RecordType);

    /// <summary>What is wrong with the enabled layers in the state, each with its layer's ID.</summary>
    public IReadOnlyList<(string Layer, Contract.Problem Problem)> LayerProblems(SessionState state) => _layerProblems.GetValue(state, s =>
    {
        var writers = _writers();
        var cannot = Inexpressible(s, writers);
        LayerRun[] runs = [.. s.Project.Enabled(s.Frameworks.Order).Select(l => l.Run).OfType<LayerRun>()];
        return
        [
            .. s.Project.Enabled(s.Frameworks.Order).Where(l => l.Run is not null)
                .Select(l => (Layer: l, Items: Generators.Of(l.Run!.Generator, s.Frameworks.Patchers, _tools).StillActive(l.Run, s.Frameworks.Read, _modlist.Data, runs)))
                .SelectMany(l => l.Items.GroupBy(i => i.Reason).Select(g => (l.Layer.Id, (Contract.Problem)new LayerSupersedes(
                    l.Layer.Name,
                    [.. g.Select(i => i.Kind == SupersededKind.Mod ? i : i with { Mod = _modlist.ModOf(i.Name) })],
                    s.Replay.ByLayer[l.Layer.Id].Select(e => e.Edit.Target).Distinct().Count())))),
            .. s.Project.Enabled(s.Frameworks.Order).Where(l => l.Framework is not null).DistinctBy(l => l.Framework, StringComparer.Ordinal)
                .Select(l => (l.Id, Failure: s.Frameworks.Layers.Failure(l.Framework!))).Where(l => l.Failure is not null)
                .Select(l => (l.Id, (Contract.Problem)l.Failure!)),
            .. s.Project.Enabled(s.Frameworks.Order).Where(l => l.Framework is not null)
                .Select(l => (Layer: l, Files: s.Frameworks.Layers.Unreported(l.Framework!)))
                .Where(l => l.Files.Count > 0)
                .Select(l => (l.Layer.Id, (Contract.Problem)new WrittenFilesDiffer(l.Layer.Name, l.Files))),
            .. s.Project.Enabled(s.Frameworks.Order).Where(l => l.Run is not null)
                .SelectMany(l => CellsSkipped.Of(l.Name, l.Run!.Settings).Select(p => (l.Id, (Contract.Problem)p))),
            .. s.Project.Enabled(s.Frameworks.Order).Select(l => (Layer: l, Edits: cannot.Of(s.Replay, l.Id)))
                .Where(l => l.Edits.Count > 0)
                .Select(l => (l.Layer.Id, (Contract.Problem)new LayerCannotExpress(
                    l.Layer.Name, writers.FirstOrDefault(w => w.Info.Id == l.Layer.Target)?.Info ?? new Contract.WriterInfo(l.Layer.Target, l.Layer.Target), l.Edits))),
        ];
    });

    // worked out again only for the records the change touched when the replay it follows on from was worked out
    private InexpressibleEdits Inexpressible(SessionState state, IReadOnlyList<Contract.IWriter> writers)
    {
        if (_inexpressible.TryGetValue(state.Replay, out var kept) && kept.WrittenBy(writers))
        {
            return kept;
        }
        var before = _previous.TryGetValue(state.Replay, out var prior) && _inexpressible.TryGetValue(prior, out var was) ? was : null;
        var made = InexpressibleEdits.Of(state.Replay, state.Project.Enabled(state.Frameworks.Order), writers, Holds, before);
        _inexpressible.AddOrUpdate(state.Replay, made);
        return made;
    }

    // whether the writer can express the Edit on its record
    private bool Holds(Contract.IWriter writer, Contract.Edits.Edit edit) =>
        _records.Known(edit.Target) is { } record && Export.Expressibility.Expressible(writer, edit, record);

    // check: refuses the state the change leaves by throwing, before it is published
    private ReplayResult Change(Action change, IProgress<ChangeProgress>? progress = null, Action<SessionState>? check = null)
    {
        lock (_lock)
        {
            Open();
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
                _records.Create(_history.Current.Actions(State.Frameworks.Order));
                _replay.Forget();
                throw;
            }
            // only the replay just before is followed on from, so the one before that is let go
            _previous.Remove(State.Replay);
            if (state.Replay.Changed is not null)
            {
                _previous.AddOrUpdate(state.Replay, State.Replay);
            }
            State = state;
            _files.Keep(_history.Layers);
            Rebuild(state);
            Warm(state);
            return state.Replay;
        }
    }

    // works out off the lock what suggestions and a new run read through the active layer, unless a later change came first; the caller holds the lock
    private void Warm(SessionState state)
    {
        if (state.Project.Enabled(state.Frameworks.Order) is [.., var top] && top.Id != state.ActiveLayer)
        {
            _ = Task.Run(() =>
            {
                if (ReferenceEquals(State.Replay, state.Replay))
                {
                    Below(state, LayerOperations.ReadBy(state.Project, null, state.ActiveLayer, state.Frameworks.Order)).Warm();
                }
            }, CancellationToken.None);
        }
    }

    // writes the framework layers and reads them again off the lock when the change left them otherwise; the caller holds the lock
    private void Rebuild(SessionState state)
    {
        var rebuild = ++_rebuild;
        _cancelRebuild?.Invoke();
        _cancelRebuild = null;
        if (state.Frameworks.Layers.IsEmpty && state.Project.Enabled(state.Frameworks.Order).All(l => l.Framework is null))
        {
            return;
        }
        if (state.Frameworks.Layers.WrittenFrom(state.Replay.WrittenOn))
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
                var frameworks = Reread(state, rebuilding.Token);
                Rebuilding?.Invoke();
                lock (_lock)
                {
                    if (_rebuild != rebuild)
                    {
                        return;
                    }
                    State = State with { Frameworks = frameworks, FrameworksPending = false, EditVersion = State.EditVersion + 1 };
                }
                Log.For("Replay").FrameworksRebuilt(state.Replay.Written.Count, started);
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

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1031", Justification = "Patchers' code can throw anything; the layers show the failure")]
    private SessionFrameworks Reread(SessionState state, CancellationToken cancel)
    {
        try
        {
            var layers = FrameworkLayers.Write(state.Replay, state.Project, state.Frameworks.Patchers.Writers, _records.KnownRecords(), _records.Of, _modlist, cancel);
            return state.Frameworks.With(layers, cancel);
        }
        catch (Exception e) when (e is not OperationCanceledException || !cancel.IsCancellationRequested)
        {
            Log.For("Replay").Caught(nameof(Reread), e);
            return state.Frameworks.Failing(state.Replay, Failures.Of(e));
        }
    }

    // creates the records the actions create, resolves the records the actions since the last replay and the Edits name, then replays
    private SessionState Refresh(SessionState before, IProgress<double>? progress)
    {
        var started = Since.Now();
        var project = _history.Current;
        var frameworks = before.Frameworks.Reading(project.PluginsOnly);
        if (frameworks != before.Frameworks)
        {
            _replay.Forget();
        }
        var actions = project.Actions(frameworks.Order);
        var (createProblems, recreated) = _records.Create(actions);
        _records.Resolve(actions.Skip(Shared(before.Actions, actions)).SelectMany(ActionTargets.Of));
        var replay = _replay.Apply(actions, frameworks.Patchers, recreated, progress, LayerMasks.Of(project)).With(createProblems).Touching(Annotated(before.Project, project));
        _records.Resolve(replay.Changed ?? replay.EditsOn.Select(e => e.Key));
        Log.For("Replay").Replayed(actions.Count, replay.EditsOn.Count, replay.Changed?.Count ?? replay.EditsOn.Count, replay.Problems.Count, started);
        return new SessionState(replay, before.EditVersion + 1, frameworks, project, _history.ActiveLayer, actions, _history.CanUndo, _history.CanRedo);
    }

    // the records whose flag or dismissed suggestions differ between the projects
    private static IEnumerable<Mutagen.Bethesda.Plugins.FormKey> Annotated(Project before, Project after) =>
    [
        .. before.Flags.Keys.Union(after.Flags.Keys).Where(k => before.Flags.GetValueOrDefault(k) != after.Flags.GetValueOrDefault(k)),
        .. before.Dismissals.Keys.Union(after.Dismissals.Keys)
            .Where(k => !(before.Dismissals.GetValueOrDefault(k) ?? Undismissed).SetEquals(after.Dismissals.GetValueOrDefault(k) ?? Undismissed)),
    ];

    private static readonly IReadOnlySet<string> Undismissed = new HashSet<string>();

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
        var written = replay.WrittenOn;
        return
        [
            .. records.Select(_records.Known).OfType<Contract.IRecordContext>().SelectMany(record =>
            {
                // the framework layers as the actions leave them, not as the frameworks last read them
                var edits = replay.EditsOn[record.FormKey].Concat(state.Frameworks.Installed(record, replay.EditsOn))
                    .Concat((written.GetValueOrDefault(record.FormKey) ?? []).Select(w => w.Edit));
                return TraitKeywords.Given(found, Contract.Edits.EffectiveContext.Of(record, edits.Select(e => e.Edit), _modlist)).Select(k => (k, record.FormKey));
            }),
        ];
    }

    /// <summary>The mask entries of the layer that leave nothing out now: the layer's rules give nothing they name over the layers below it.</summary>
    public IReadOnlyList<MaskEntry> UnusedMask(string layer) => UnusedMask(State, layer);

    /// <inheritdoc cref="UnusedMask(string)"/>
    /// <param name="state">The state whose replay is read.</param>
    /// <param name="layer">The layer's ID.</param>
    public IReadOnlyList<MaskEntry> UnusedMask(SessionState state, string layer)
    {
        if (state.Project.Layers.FirstOrDefault(l => l.Id == layer) is not { Mask.Count: > 0 } masked)
        {
            return [];
        }
        var bare = state.Project with { Layers = [.. state.Project.Layers.Select(l => l.Id == layer ? l with { Mask = [] } : l)] };
        var trial = Below(state, LayerOperations.Through(state.Project, layer, state.Frameworks.Order)).Masked(masked.Mask.Select(m => m.Record).ToHashSet(), LayerMasks.Of(bare));
        var given = trial.ByLayer[layer].ToLookup(e => e.Edit.Target);
        var traits = masked.Rules.SelectMany(r => r.Changes.OfType<Contract.Edits.HasTrait>()).Select(t => t.Trait).ToHashSet(StringComparer.Ordinal);
        bool Used(MaskEntry entry) => entry.Part is not { } part
            ? given[entry.Record].Any() || (trial.Traits.GetValueOrDefault(entry.Record)?.Keys.Any(traits.Contains) ?? false)
            : given[entry.Record].Any(e => Contract.Edits.ChangeParts.Of(e.Edit.Change) == part)
              || (part.Kind == Contract.Edits.ChangePartKind.Trait && (trial.Traits.GetValueOrDefault(entry.Record)?.ContainsKey((string)part.Key!) ?? false));
        return [.. masked.Mask.Where(m => !Used(m))];
    }

    /// <summary>The records as the state's enabled layers a project keeps leave them, as <see cref="LayerOperations.Through"/> or
    /// <see cref="LayerOperations.Below"/> keeps them.</summary>
    /// <param name="state">The state whose replay is read.</param>
    /// <param name="kept">The project with only the lowest enabled layers in game order still enabled.</param>
    public LayersBelow Below(SessionState state, Project kept)
    {
        var order = state.Frameworks.Order;
        var enabled = state.Project.Enabled(order);
        var layers = kept.Enabled(order).Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        var key = string.Join('\n', enabled.Where(l => layers.Contains(l.Id)).Select(l => l.Id));
        return _below.GetOrCreateValue(state.Replay).GetOrAdd(key, _ => new(() =>
        {
            var before = _previous.TryGetValue(state.Replay, out var prior) && _below.TryGetValue(prior, out var earlier) && earlier.TryGetValue(key, out var was) && was.IsValueCreated
                ? was.Value
                : null;
            var made = enabled.Where(l => layers.Contains(l.Id)).SelectMany(l => l.Created).Select(c => c.Record).ToHashSet();
            var gone = enabled.Where(l => !layers.Contains(l.Id)).SelectMany(l => l.Created).Select(c => c.Record).Where(r => !made.Contains(r)).ToHashSet();
            var (actions, own) = (kept.Actions(order), LayerMasks.Of(state.Project));
            return new LayersBelow(state.Replay, enabled.All(l => layers.Contains(l.Id)) ? null : layers, gone, made, (records, masks) =>
            {
                _records.Resolve(records);
                return _replay.Trial(actions, state.Frameworks.Patchers, records, masks ?? own, state.Replay);
            }, before);
        })).Value;
    }

    internal ReplayResult Trial(IReadOnlyList<ProjectAction> actions, IReadOnlySet<FormKey> records)
    {
        _records.Resolve(records);
        return _replay.Trial(actions, State.Frameworks.Patchers, records, LayerMasks.Of(State.Project));
    }
}
