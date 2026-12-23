// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>Runtime layers run in turn on a record, each handed it as the Edits before any layer and the earlier layers leave it.</summary>
public sealed class RuntimeChain
{
    private readonly IModlistContext _modlist;
    private readonly Func<string, string?> _modOf;
    private readonly Func<ILookup<FormKey, AppliedEdit>> _edits;
    private readonly Func<IReadOnlyDictionary<FormKey, IRecordContext>?> _created;
    private readonly Func<RuntimeOrigin, Edit, EditOrigin> _origin;
    private readonly int[] _readers;
    private readonly Earlier[] _read;
    private readonly ConcurrentDictionary<FormKey, Run> _runs = [];
    // the runs for Edits other than the current ones, such as those of the layers below one, kept apart so they never displace the current runs
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<ILookup<FormKey, AppliedEdit>, ConcurrentDictionary<FormKey, Run>> _aside = [];
    private readonly Lock _versionsGate = new();
    // the chain this one replaces, whose runs it takes over as far as they hold; null for none, and the chain before that is let go
    private RuntimeChain? _before;
    private readonly int _firstReplaced;
    // for each layer, whether it reads records across as the chain before handed them: it is no reader, or none of the layers replaced, nor a reader
    // reading what they change, can change a record of a type it reads
    private readonly bool[] _readsAsBefore;
    // versions of what readers read, unique across chains so a layer's cache from another chain never passes for current
    private static long _lastVersion;
    // a number for each lookup of every record's Edits, so a run tells the Edits it was last run with without holding them
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ILookup<FormKey, AppliedEdit>, System.Runtime.CompilerServices.StrongBox<long>> Stamps = [];
    private static long _lastStamp;
    private (ILookup<FormKey, AppliedEdit> All, long[] Versions)? _versions;

    // the Edits the call in progress on this flow was handed, which a layer reading across records reads the other records with
    private readonly AsyncLocal<ILookup<FormKey, AppliedEdit>?> _calling = new();

    /// <param name="layers">The layers in the order their frameworks patch in game.</param>
    /// <param name="modlist">Resolves keywords named by editor ID.</param>
    /// <param name="modOf">The mod that installs a data file, null for none.</param>
    /// <param name="recordsOf">Every record of a type as the load order leaves it, for layers that read across records.</param>
    /// <param name="edits">Every record's Edits the game has from plugins before any layer runs, such as the project's, as they are now; for a
    /// layer reading across records outside <see cref="Effects"/> and <see cref="Matches"/>.</param>
    /// <param name="working">Told the work a layer reading across records does; null to tell nothing.</param>
    /// <param name="origin">Where an Edit a layer makes comes from, given the line that decides it; null for that line.</param>
    /// <param name="before">The chain this one replaces, with the same frameworks in the same order, some of them over other rule files; null for none.</param>
    /// <param name="created">The records the project creates, as a new object whenever they change, a record with no Edits among them; null when it creates none.</param>
    public RuntimeChain(
        IReadOnlyList<IRuntimeLayer> layers, IModlistContext modlist, Func<string, string?> modOf, Func<string, IReadOnlyList<IRecordContext>> recordsOf,
        Func<ILookup<FormKey, AppliedEdit>> edits, IProgress<RuntimeWork?>? working = null, Func<RuntimeOrigin, Edit, EditOrigin>? origin = null, RuntimeChain? before = null,
        Func<IReadOnlyDictionary<FormKey, IRecordContext>?>? created = null)
    {
        (Layers, _modlist, _modOf, _edits, _origin, _created) = (layers, modlist, modOf, edits, origin ?? ((line, _) => line), created ?? (static () => null));
        if (before is not null && before.Layers.Count == layers.Count && layers.Zip(before.Layers).All(p => p.First.Info.Name == p.Second.Info.Name))
        {
            (_before, before._before) = (before, null);
            _firstReplaced = Enumerable.Range(0, layers.Count).FirstOrDefault(i => !ReferenceEquals(layers[i], before.Layers[i]), layers.Count);
        }
        _readsAsBefore = _before is { } replaced ? ReadingAsBefore(layers, replaced.Layers) : [.. layers.Select(_ => false)];
        var progress = working ?? new Progress<RuntimeWork?>();
        _readers = [.. Enumerable.Range(0, layers.Count).Where(i => layers[i].Info.Reads is { Count: > 0 })];
        _read = [.. _readers.Select(i => new Earlier(this, i, layers[i].Info.Reads!, recordsOf, progress))];
        for (var r = 0; r < _readers.Length; r++)
        {
            // a reader whose records the layers replaced cannot change reads them as before, so it keeps the version of what it read
            if (_before is { } old && _readsAsBefore[_readers[r]] && ReferenceEquals(layers[_readers[r]], old.Layers[_readers[r]]) && Array.IndexOf(old._readers, _readers[r]) is var kept and >= 0)
            {
                _read[r].TakeOver(old._read[kept]);
            }
            layers[_readers[r]].Connect(_read[r]);
        }
    }

    public IReadOnlyList<IRuntimeLayer> Layers { get; }

    // a layer is handed the records of a type as before while no layer replaced ahead of it, old or new, gives Edits to that type, nor a reader ahead
    // of it reading such a type changes it
    private static bool[] ReadingAsBefore(IReadOnlyList<IRuntimeLayer> layers, IReadOnlyList<IRuntimeLayer> before)
    {
        var asBefore = new bool[layers.Count];
        HashSet<string>? changed = [];
        for (var i = 0; i < layers.Count; i++)
        {
            var info = layers[i].Info;
            asBefore[i] = info.Reads is not { Count: > 0 } reads || (changed is not null && !changed.Overlaps(reads));
            if (!ReferenceEquals(layers[i], before[i]))
            {
                changed = info.Types is { } types && before[i].Info.Types is { } was && changed is not null ? [.. changed, .. types, .. was] : null;
            }
            else if (!asBefore[i])
            {
                changed = info.ReadsChange is { } changes && changed is not null ? [.. changed, .. changes] : null;
            }
        }
        return asBefore;
    }

    /// <summary>What the first <paramref name="count"/> layers do to the record.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="count">How many layers to run, from the first.</param>
    /// <param name="all">Every record's Edits before any layer runs, which a layer reading across records reads the others with; a new lookup
    /// when any of them changes, which is how such a layer is run again.</param>
    public IReadOnlyList<AppliedEdit> Effects(IRecordContext record, int count, ILookup<FormKey, AppliedEdit> all)
    {
        var (run, stamp) = (RunOf(record, all), StampOf(all));
        var outputs = Bring(run, record, all, stamp, count);
        lock (run)
        {
            if (!Keeps(run, stamp, count))
            {
                return [.. outputs.SelectMany(o => o.Edits)];
            }
            if (!run.Effects.TryGetValue(count, out var effects))
            {
                run.Effects[count] = effects = [.. run.Outputs.Take(count).SelectMany(o => o.Edits)];
            }
            return effects;
        }
    }

    /// <summary>Every rule each layer matches on the record, in the order the layers patch, each handed the record as the layers before leave it.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="all">As for <see cref="Effects"/>.</param>
    public IReadOnlyList<RecordRule> Matches(IRecordContext record, ILookup<FormKey, AppliedEdit> all) =>
    [
        .. Layers.SelectMany((layer, i) => (Untrusted.Try(() => Calling(all, () => layer.Matches(Handed(record, i, all)).ToList())) ?? [])
            .Select(m => new RecordRule(layer.Info.Name, _modOf(m.Source.Path), m.Source, m.Changes, m.Decided, Roll: m.Roll))),
    ];

    /// <summary>The layers that may change the record besides what <see cref="Effects"/> gives, by a roll the game makes, by name.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="all">As for <see cref="Effects"/>.</param>
    public IReadOnlyList<string> Rolling(IRecordContext record, ILookup<FormKey, AppliedEdit> all) =>
        [.. Bring(RunOf(record, all), record, all, StampOf(all), Layers.Count).Zip(Layers).Where(o => o.First.Rolled is not null).Select(o => o.Second.Info.Name)];

    /// <summary>The record as its Edits and the first <paramref name="count"/> layers leave it: the same object while none of that changes, so what
    /// patchers keep by record holds; callers only read it.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="count">How many layers to run, from the first.</param>
    /// <param name="all">As for <see cref="Effects"/>.</param>
    public IRecordContext Effective(IRecordContext record, int count, ILookup<FormKey, AppliedEdit> all) => Handed(record, count, all);

    // the Edits a layer reading across records reads the others with: those of the call in progress, else the latest
    private ILookup<FormKey, AppliedEdit> Current => _calling.Value ?? _edits();

    // the record as its Edits and the first count layers leave it; the same object while none of that changes
    private EffectiveContext Handed(IRecordContext record, int count, ILookup<FormKey, AppliedEdit> all)
    {
        var (run, stamp) = (RunOf(record, all), StampOf(all));
        var outputs = Bring(run, record, all, stamp, count);
        lock (run)
        {
            if (!Keeps(run, stamp, count))
            {
                return Leaving(run.Project, record, outputs);
            }
            if (!run.Handed.TryGetValue(count, out var handed))
            {
                var earlier = run.Handed.Keys.Where(k => k < count).DefaultIfEmpty(-1).Max();
                run.Handed[count] = handed = Leaving(run.Project, record, run.Outputs.GetRange(0, count), earlier < 0 ? null : (run.Handed[earlier], earlier));
            }
            return handed;
        }
    }

    // whether the run holds the first count layers' Edits for these Edits of every record; the caller holds the run
    private static bool Keeps(Run run, long stamp, int count) => run.Edits == stamp && run.Outputs.Count >= count;

    private static long StampOf(ILookup<FormKey, AppliedEdit> all) =>
        Stamps.GetValue(all, static _ => new System.Runtime.CompilerServices.StrongBox<long>(Interlocked.Increment(ref _lastStamp))).Value;

    // the record's run, kept while its Edits are the same; one run per record however many ask at once
    private Run RunOf(IRecordContext record, ILookup<FormKey, AppliedEdit> all)
    {
        var project = all[record.FormKey].Select(e => e.Edit);
        var runs = RunsFor(all);
        Run? run = null;
        while (true)
        {
            var cached = runs.GetValueOrDefault(record.FormKey);
            if (cached is not null && cached.Holds(record, project))
            {
                return cached;
            }
            if (cached is not null)
            {
                // the run it displaces is kept one deep, so taking a change back finds the record's run as it was
                lock (cached)
                {
                    if (cached.Previous is { } previous && previous.Holds(record, project) && runs.TryUpdate(record.FormKey, previous, cached))
                    {
                        (previous.Previous, cached.Previous) = (cached, null);
                        return previous;
                    }
                }
            }
            // made once, however many times another asker publishes first
            run ??= Made(record, project, all, runs);
            if (cached is null ? runs.TryAdd(record.FormKey, run) : Displaces(runs, record.FormKey, run, cached))
            {
                return run;
            }
        }
    }

    private Run Made(IRecordContext record, IEnumerable<Edit> project, ILookup<FormKey, AppliedEdit> all, ConcurrentDictionary<FormKey, Run> runs)
    {
        var run = new Run([.. project], record.Base);
        if (ReferenceEquals(runs, _runs) && _before is { } before && before._runs.GetValueOrDefault(record.FormKey) is { } old && ReferenceEquals(old.Base, record.Base)
            && old.Project.SequenceEqual(run.Project))
        {
            Carry(before, old, run, record, all);
        }
        return run;
    }

    private static bool Displaces(ConcurrentDictionary<FormKey, Run> runs, FormKey record, Run run, Run cached)
    {
        lock (cached)
        {
            if (!runs.TryUpdate(record, run, cached))
            {
                return false;
            }
            (run.Previous, cached.Previous) = (cached, null);
            return true;
        }
    }

    // takes over what the chain before did to the record, layer by layer while each would do it alike: a layer kept as it was, handed the record
    // alike, does; one replaced does when it says so; a layer reading across records after one replaced does only for a type its reading cannot change
    private void Carry(RuntimeChain before, Run old, Run run, IRecordContext record, ILookup<FormKey, AppliedEdit> all)
    {
        Output[] outputs;
        Dictionary<int, EffectiveContext> handedBefore;
        long[]? seen;
        lock (old)
        {
            (outputs, handedBefore, seen) = ([.. old.Outputs], old.Handed.ToDictionary(), old.Versions);
        }
        var limit = Math.Min(outputs.Length, seen is null ? 0 : before.FirstStale(seen, before.VersionsOf(all), record.RecordType));
        for (var i = 0; i < limit; i++)
        {
            var layer = Layers[i];
            var replaced = !ReferenceEquals(layer, before.Layers[i]);
            if (!_readsAsBefore[i] && (layer.Info.ReadsChange is not { } changes || changes.Contains(record.RecordType)))
            {
                break;
            }
            if (replaced)
            {
                var handed = handedBefore.GetValueOrDefault(i) ?? Leaving(run.Project, record, run.Outputs);
                var expanded = new RuntimeOutcome([.. outputs[i].Edits.Select(a => new RuntimeEdit(a.Edit, RuntimeOf(a.Origin).Rule))], outputs[i].Rolled);
                if (!(Untrusted.Run(() => Calling(all, () => layer.ExpandsAsBefore(before.Layers[i], handed, expanded))).TryGet(out var alike, out _) && alike))
                {
                    break;
                }
            }
            run.Outputs.Add(i < _firstReplaced ? outputs[i]
                : outputs[i] with { Edits = [.. outputs[i].Edits.Select(a => new AppliedEdit(a.Edit, _origin(RuntimeOf(a.Origin), a.Edit)))] });
        }
        // the same objects handed on, so what a layer keeps by record holds
        foreach (var (count, handed) in handedBefore.Where(h => h.Key <= run.Outputs.Count))
        {
            run.Handed[count] = handed;
        }
        (run.Edits, run.Versions) = (StampOf(all), VersionsOf(all));
    }

    private static RuntimeOrigin RuntimeOf(EditOrigin origin) => origin switch
    {
        RuntimeOrigin runtime => runtime,
        LayerOrigin layer => layer.Runtime,
        _ => throw new InvalidOperationException($"A runtime layer's Edit came from {origin}"),
    };

    // runs work handed the Edits, restoring those of any call it is part of
    private T Calling<T>(ILookup<FormKey, AppliedEdit> all, Func<T> work)
    {
        var outer = _calling.Value;
        _calling.Value = all;
        try
        {
            return work();
        }
        finally
        {
            _calling.Value = outer;
        }
    }

    private EffectiveContext Leaving(IReadOnlyList<Edit> project, IRecordContext record, IReadOnlyList<Output> outputs)
    {
        var context = EffectiveContext.Of(record, [.. project, .. outputs.SelectMany(o => o.Edits).Select(e => e.Edit)], _modlist);
        if (outputs.Any(o => o.Rolled is not null))
        {
            context.Possible = EffectiveContext.Of(record, [.. project, .. outputs.SelectMany(o => o.Rolled ?? o.Edits.Select(e => e.Edit))], _modlist);
        }
        return context;
    }

    // as above, the one handed at an earlier layer again while no layer since gave Edits
    private EffectiveContext Leaving(IReadOnlyList<Edit> project, IRecordContext record, List<Output> outputs, (EffectiveContext Context, int At)? last)
    {
        if (last is { } earlier)
        {
            var unchanged = true;
            for (var i = earlier.At; i < outputs.Count && unchanged; i++)
            {
                unchanged = outputs[i] is { Edits.Count: 0, Rolled: null };
            }
            if (unchanged)
            {
                return earlier.Context;
            }
        }
        return Leaving(project, record, outputs);
    }

    // what the first count layers do to the record, kept on its run while it is asked with the same Edits of every record
    // the run is locked only between layers, never while one runs, so a layer reading other records, this one among them, waits on no other's
    private List<Output> Bring(Run run, IRecordContext record, ILookup<FormKey, AppliedEdit> all, long stamp, int count)
    {
        var outputs = new List<Output>();
        (EffectiveContext Context, int At)? last = null;
        while (true)
        {
            EffectiveContext? handed = null;
            IRuntimeLayer layer;
            lock (run)
            {
                Align(run, record.RecordType, all, stamp);
                outputs.AddRange(run.Outputs.Skip(outputs.Count).Take(count - outputs.Count));
                if (outputs.Count >= count)
                {
                    return outputs;
                }
                layer = Layers[outputs.Count];
                if (layer.Info.Types is not { } types || types.Contains(record.RecordType))
                {
                    // kept only when a layer reading across records asks for it, as one for every layer of every record listed adds up
                    handed = (run.Outputs.Count == outputs.Count ? run.Handed.GetValueOrDefault(outputs.Count) : null) ?? Leaving(run.Project, record, outputs, last);
                    last = (handed, outputs.Count);
                }
            }
            var output = handed is null ? Output.None : Untrusted.Try(() => Calling(all, () => Told(layer, layer.Outcome(handed)))) ?? Output.None;
            lock (run)
            {
                // another asker may have run the layer meanwhile, or asked with other Edits
                if (run.Edits == stamp && run.Outputs.Count == outputs.Count)
                {
                    run.Outputs.Add(output);
                }
            }
            outputs.Add(output);
        }
    }

    private Output Told(IRuntimeLayer layer, RuntimeOutcome outcome) => outcome is { Edits.Count: 0, Rolled: null } ? Output.None : new(
        [
            .. outcome.Edits.Where(e => layer.Info.Changes.Contains(e.Edit.Change.GetType()))
                .Select(e => new AppliedEdit(e.Edit, _origin(new RuntimeOrigin(layer.Info.Name, e.Source, _modOf(e.Source.Path)), e.Edit))),
        ],
        outcome.Rolled);

    // drops what layers did that other Edits of every record may change for a record of the type; the caller holds the run
    private void Align(Run run, string recordType, ILookup<FormKey, AppliedEdit> all, long stamp)
    {
        if (run.Edits == stamp)
        {
            return;
        }
        var now = VersionsOf(all);
        var from = run.Versions is { } seen ? FirstStale(seen, now, recordType) : 0;
        if (run.Outputs.Count > from)
        {
            run.Outputs.RemoveRange(from, run.Outputs.Count - from);
            foreach (var stale in run.Handed.Keys.Where(k => k > from).ToList())
            {
                run.Handed.Remove(stale);
            }
            foreach (var stale in run.Effects.Keys.Where(k => k > from).ToList())
            {
                run.Effects.Remove(stale);
            }
        }
        (run.Edits, run.Versions) = (stamp, now);
    }

    private bool IsCurrent(ILookup<FormKey, AppliedEdit> all) => ReferenceEquals(all, _edits());

    private ConcurrentDictionary<FormKey, Run> RunsFor(ILookup<FormKey, AppliedEdit> all) => IsCurrent(all) ? _runs : _aside.GetValue(all, static _ => []);

    // each reading layer's version of what it reads for the Edits, worked out once per Edits
    private long[] VersionsOf(ILookup<FormKey, AppliedEdit> all)
    {
        if (!IsCurrent(all))
        {
            return [.. _read.Select(r => r.VersionOf(all))];
        }
        lock (_versionsGate)
        {
            if (_versions is not { } known || !ReferenceEquals(known.All, all))
            {
                _versions = known = (all, [.. _read.Select(r => r.VersionOf(all))]);
            }
            return known.Versions;
        }
    }

    // the first layer whose Edits on a record of the type may differ: a reader whose records read differ, or whose types read an earlier such reader
    // changes, and that changes the type from what it reads
    private int FirstStale(long[] seen, long[] now, string recordType)
    {
        List<IReadOnlySet<string>?> changing = [];
        for (var r = 0; r < _readers.Length; r++)
        {
            var info = Layers[_readers[r]].Info;
            if (seen[r] == now[r] && !changing.Any(c => c is null || c.Overlaps(info.Reads!)))
            {
                continue;
            }
            if (info.ReadsChange is not { } changes || changes.Contains(recordType))
            {
                return _readers[r];
            }
            changing.Add(changes);
        }
        return Layers.Count;
    }

    // what a layer does to a record, as its RuntimeOutcome tells it
    private sealed record Output(IReadOnlyList<AppliedEdit> Edits, IReadOnlyList<Edit>? Rolled)
    {
        public static Output None { get; } = new([], null);
    }

    // a record's run: the Edits it was handed before any layer, every record's Edits when last run, and each layer's Edits as far as it has gone
    private sealed class Run(IReadOnlyList<Edit> project, IRecordContext @base)
    {
        public IReadOnlyList<Edit> Project => project;

        // the run this one displaced for the record, itself holding none
        public Run? Previous { get; set; }

        // whether the run is the record's with these Edits of its own
        public bool Holds(IRecordContext record, IEnumerable<Edit> edits) => ReferenceEquals(Base, record.Base) && Project.SequenceEqual(edits);

        // the record read from the load order, so one read again starts a run of its own
        public IRecordContext Base => @base;

        // the stamp of every record's Edits when last run, 0 for none
        public long Edits { get; set; }

        // each reading layer's version when the outputs were last aligned
        public long[]? Versions { get; set; }

        public List<Output> Outputs { get; } = [];

        // the record handed to the layer at each index, as the layers before it leave it
        public Dictionary<int, EffectiveContext> Handed { get; } = [];

        // what the first so many layers do, as Effects answers it
        public Dictionary<int, IReadOnlyList<AppliedEdit>> Effects { get; } = [];
    }

    // the records a layer reads, run through the layers before it only
    private sealed class Earlier(
        RuntimeChain chain, int layer, IReadOnlySet<string> reads, Func<string, IReadOnlyList<IRecordContext>> recordsOf, IProgress<RuntimeWork?> progress) : IRuntimeRecords
    {
        private readonly Lock _gate = new();
        private ILookup<FormKey, AppliedEdit>? _seen;
        private IReadOnlyDictionary<FormKey, IRecordContext>? _seenCreated;
        private (long Version, IReadOnlyDictionary<FormKey, IRecordContext>? Created, Dictionary<string, Dictionary<FormKey, IRecordContext>> Records)? _byForm;
        // a version of its own for each lookup other than the current Edits, so reading those leaves what was read of the current ones be
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<ILookup<FormKey, AppliedEdit>, System.Runtime.CompilerServices.StrongBox<long>> _aside = [];
        private long _version;
        // the version of the Edits of the records it reads alone
        private long _raw;
        // the earlier readers whose changes can reach a type it reads, and their versions as last seen
        private Earlier[]? _upstream;
        private long[] _upstreamSeen = [];

        public IProgress<RuntimeWork?> Progress => progress;

        /// <summary>Starts from what the same layer read in the chain before: the Edits it last saw, its version and the records it looked up.</summary>
        public void TakeOver(Earlier before)
        {
            lock (before._gate)
            {
                // each type's records are only read once looked up; which types were looked up is each chain's own
                (_seen, _seenCreated, _version, _raw, _upstreamSeen) = (before._seen, before._seenCreated, before._version, before._raw, [.. before._upstreamSeen]);
                _byForm = before._byForm is { } known ? (known.Version, known.Created, new(known.Records)) : null;
            }
        }

        public long Version => VersionOf(chain.Current);

        // whether a record of a type it reads has other Edits in the one than in the other: of the records with Edits in either, where both lookups
        // keep each record's list, else of every record of those types
        private bool Differ(ILookup<FormKey, AppliedEdit> seen, ILookup<FormKey, AppliedEdit> all, IReadOnlyDictionary<FormKey, IRecordContext>? created)
        {
            if (seen is EditsByRecord { Lists: var before } && all is EditsByRecord { Lists: var after })
            {
                foreach (var (key, list) in after)
                {
                    if (!(before.TryGetValue(key, out var was) && (ReferenceEquals(was, list) || Same(was, list))) && Read(key, created))
                    {
                        return true;
                    }
                }
                return before.Keys.Any(k => !after.ContainsKey(k) && Read(k, created));
            }
            return reads.Any(t => recordsOf(t).Any(r => !Same(seen[r.FormKey], all[r.FormKey])));
        }

        // a record the project creates by the type it is made as; one whose type cannot be told, or one the project no longer makes, counts as read
        private bool Read(FormKey record, IReadOnlyDictionary<FormKey, IRecordContext>? created) =>
            record.ModKey == ProjectRecords.Plugin
                ? created?.GetValueOrDefault(record) is not { } made || reads.Contains(made.RecordType)
                : reads.Any(t => chain._modlist.IsRecordType(record, t) != false);

        // whether the records the project creates of the types it reads are made alike in both
        private bool MadeAlike(IReadOnlyDictionary<FormKey, IRecordContext>? before, IReadOnlyDictionary<FormKey, IRecordContext>? now)
        {
            if (ReferenceEquals(before, now))
            {
                return true;
            }
            IEnumerable<(FormKey Key, string Type, string? EditorId)> Read(IReadOnlyDictionary<FormKey, IRecordContext>? made) =>
                (made ?? new Dictionary<FormKey, IRecordContext>()).Values.Where(r => reads.Contains(r.RecordType)).Select(r => (r.FormKey, r.RecordType, r.EditorId));
            return Read(before).ToHashSet().SetEquals(Read(now));
        }

        private static bool Same(IEnumerable<AppliedEdit> first, IEnumerable<AppliedEdit> second) => first.Select(e => e.Edit).SequenceEqual(second.Select(e => e.Edit));

        private Earlier[] Upstream() => _upstream ??=
        [
            .. chain._read.Where(r => r.Index < layer && (chain.Layers[r.Index].Info.ReadsChange is not { } changes || changes.Overlaps(reads))),
        ];

        private int Index => layer;

        // a new version only once the Edits of a record of a type the layer reads differ, or an earlier reader changing such a type has a new one, so a
        // change to other records leaves what it read be
        public long VersionOf(ILookup<FormKey, AppliedEdit> all)
        {
            if (!chain.IsCurrent(all) && !ReferenceEquals(all, _seen))
            {
                return _aside.GetValue(all, static _ => new System.Runtime.CompilerServices.StrongBox<long>(Interlocked.Increment(ref _lastVersion))).Value;
            }
            var created = chain._created();
            var upstream = Upstream();
            lock (_gate)
            {
                var changed = false;
                if (_seen is null)
                {
                    (_seen, _seenCreated, _raw, changed) = (all, created, Interlocked.Increment(ref _lastVersion), true);
                }
                else if (!ReferenceEquals(all, _seen) || !ReferenceEquals(created, _seenCreated))
                {
                    if (!MadeAlike(_seenCreated, created) || Differ(_seen, all, created))
                    {
                        (_raw, changed) = (Interlocked.Increment(ref _lastVersion), true);
                    }
                    (_seen, _seenCreated) = (all, created);
                }
                if (_upstreamSeen.Length != upstream.Length)
                {
                    _upstreamSeen = new long[upstream.Length];
                }
                // earlier readers only, so the gates are always taken in the same order
                for (var i = 0; i < upstream.Length; i++)
                {
                    if (upstream[i].VersionOf(all) is var seen && seen != _upstreamSeen[i])
                    {
                        (_upstreamSeen[i], changed) = (seen, true);
                    }
                }
                if (changed)
                {
                    _version = Interlocked.Increment(ref _lastVersion);
                }
                return _version;
            }
        }

        public IRecordContext? Record(FormKey form, string recordType) =>
            !reads.Contains(recordType)
                ? throw new ArgumentException($"The layer does not name {recordType} among the types it reads", nameof(recordType))
                : ByForm(recordType).GetValueOrDefault(form) is { } found ? chain.Handed(found, layer, chain.Current) : null;

        // the type's records by form, read again once the Edits of the records the layer reads or the records the project creates change
        private Dictionary<FormKey, IRecordContext> ByForm(string recordType)
        {
            _ = Version;
            var created = chain._created();
            lock (_gate)
            {
                if (_byForm is not { } known || known.Version != _raw || !ReferenceEquals(known.Created, created))
                {
                    _byForm = known = (_raw, created, []);
                }
                if (!known.Records.TryGetValue(recordType, out var byForm))
                {
                    known.Records[recordType] = byForm = recordsOf(recordType).ToDictionary(r => r.FormKey);
                }
                return byForm;
            }
        }

        public IReadOnlyList<IRecordContext> All(string recordType) =>
            reads.Contains(recordType)
                ? new Handing(chain, layer, recordsOf(recordType))
                : throw new ArgumentException($"The layer does not name {recordType} among the types it reads", nameof(recordType));
    }

    // runs each record through the layers before as it is read
    private sealed class Handing(RuntimeChain chain, int layer, IReadOnlyList<IRecordContext> records) : IReadOnlyList<IRecordContext>
    {
        private readonly ILookup<FormKey, AppliedEdit> _all = chain.Current;

        public int Count => records.Count;

        public IRecordContext this[int index] => chain.Handed(records[index], layer, _all);

        public IEnumerator<IRecordContext> GetEnumerator() => records.Select(r => (IRecordContext)chain.Handed(r, layer, _all)).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
