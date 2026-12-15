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
    private readonly Func<RuntimeOrigin, Edit, EditOrigin> _origin;
    private readonly int _firstReader;
    private readonly ConcurrentDictionary<FormKey, Run> _runs = [];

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
    public RuntimeChain(
        IReadOnlyList<IRuntimeLayer> layers, IModlistContext modlist, Func<string, string?> modOf, Func<string, IReadOnlyList<IRecordContext>> recordsOf,
        Func<ILookup<FormKey, AppliedEdit>> edits, IProgress<RuntimeWork?>? working = null, Func<RuntimeOrigin, Edit, EditOrigin>? origin = null)
    {
        (Layers, _modlist, _modOf, _edits, _origin) = (layers, modlist, modOf, edits, origin ?? ((line, _) => line));
        var progress = working ?? new Progress<RuntimeWork?>();
        _firstReader = layers.Select((l, i) => l.Info.Reads is { Count: > 0 } ? i : (int?)null).FirstOrDefault(i => i is not null) ?? layers.Count;
        for (var i = 0; i < layers.Count; i++)
        {
            if (layers[i].Info.Reads is { Count: > 0 } reads)
            {
                layers[i].Connect(new Earlier(this, i, reads, recordsOf, progress));
            }
        }
    }

    public IReadOnlyList<IRuntimeLayer> Layers { get; }

    /// <summary>What the first <paramref name="count"/> layers do to the record.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="count">How many layers to run, from the first.</param>
    /// <param name="all">Every record's Edits before any layer runs, which a layer reading across records reads the others with; a new lookup
    /// when any of them changes, which is how such a layer is run again.</param>
    public IReadOnlyList<AppliedEdit> Effects(IRecordContext record, int count, ILookup<FormKey, AppliedEdit> all)
    {
        var run = RunOf(record, all);
        var outputs = Bring(run, record, all, count);
        lock (run)
        {
            if (!Keeps(run, all, count))
            {
                return [.. outputs.SelectMany(o => o)];
            }
            if (!run.Effects.TryGetValue(count, out var effects))
            {
                run.Effects[count] = effects = [.. run.Outputs.Take(count).SelectMany(o => o)];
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
            .Select(m => new RecordRule(layer.Info.Name, _modOf(m.Source.Path), m.Source, m.Changes, m.Decided))),
    ];

    // the Edits a layer reading across records reads the others with: those of the call in progress, else the latest
    private ILookup<FormKey, AppliedEdit> Current => _calling.Value ?? _edits();

    // the record as its Edits and the first count layers leave it; the same object while none of that changes
    private EffectiveContext Handed(IRecordContext record, int count, ILookup<FormKey, AppliedEdit> all)
    {
        var run = RunOf(record, all);
        var outputs = Bring(run, record, all, count);
        lock (run)
        {
            if (!Keeps(run, all, count))
            {
                return Leaving(run.Project, record, outputs);
            }
            if (!run.Handed.TryGetValue(count, out var handed))
            {
                run.Handed[count] = handed = Leaving(run.Project, record, run.Outputs.Take(count));
            }
            return handed;
        }
    }

    // whether the run holds the first count layers' Edits for these Edits of every record; the caller holds the run
    private static bool Keeps(Run run, ILookup<FormKey, AppliedEdit> all, int count) => ReferenceEquals(run.Edits, all) && run.Outputs.Count >= count;

    // the record's run, kept while its Edits are the same
    private Run RunOf(IRecordContext record, ILookup<FormKey, AppliedEdit> all)
    {
        var project = all[record.FormKey].Select(e => e.Edit);
        return _runs.TryGetValue(record.FormKey, out var cached) && cached.Project.SequenceEqual(project) ? cached : new Run([.. project]);
    }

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

    private EffectiveContext Leaving(IReadOnlyList<Edit> project, IRecordContext record, IEnumerable<IReadOnlyList<AppliedEdit>> outputs) =>
        EffectiveContext.Of(record, [.. project, .. outputs.SelectMany(o => o).Select(e => e.Edit)], _modlist);

    // what the first count layers do to the record, kept on its run while it is asked with the same Edits of every record
    // the run is locked only between layers, never while one runs, so a layer reading other records, this one among them, waits on no other's
    private List<IReadOnlyList<AppliedEdit>> Bring(Run run, IRecordContext record, ILookup<FormKey, AppliedEdit> all, int count)
    {
        var outputs = new List<IReadOnlyList<AppliedEdit>>();
        while (true)
        {
            EffectiveContext handed;
            lock (run)
            {
                Align(run, all);
                outputs.AddRange(run.Outputs.Skip(outputs.Count).Take(count - outputs.Count));
                _runs[record.FormKey] = run;
                if (outputs.Count >= count)
                {
                    return outputs;
                }
                // kept only when a layer reading across records asks for it, as one for every layer of every record listed adds up
                handed = (run.Outputs.Count == outputs.Count ? run.Handed.GetValueOrDefault(outputs.Count) : null) ?? Leaving(run.Project, record, outputs);
            }
            var layer = Layers[outputs.Count];
            var output = Untrusted.Try(() => Calling(all, () => layer.Expand(handed)
                .Where(e => layer.Info.Changes.Contains(e.Edit.Change.GetType()))
                .Select(e => new AppliedEdit(e.Edit, _origin(new RuntimeOrigin(layer.Info.Name, e.Source, _modOf(e.Source.Path)), e.Edit)))
                .ToList())) ?? [];
            lock (run)
            {
                // another asker may have run the layer meanwhile, or asked with other Edits
                if (ReferenceEquals(run.Edits, all) && run.Outputs.Count == outputs.Count)
                {
                    run.Outputs.Add(output);
                }
            }
            outputs.Add(output);
        }
    }

    // drops what a layer reading across records did with other Edits of every record; the caller holds the run
    private void Align(Run run, ILookup<FormKey, AppliedEdit> all)
    {
        if (!ReferenceEquals(run.Edits, all))
        {
            if (run.Outputs.Count > _firstReader)
            {
                run.Outputs.RemoveRange(_firstReader, run.Outputs.Count - _firstReader);
                foreach (var stale in run.Handed.Keys.Where(k => k > _firstReader).ToList())
                {
                    run.Handed.Remove(stale);
                }
                foreach (var stale in run.Effects.Keys.Where(k => k > _firstReader).ToList())
                {
                    run.Effects.Remove(stale);
                }
            }
            run.Edits = all;
        }
    }

    // a record's run: the Edits it was handed before any layer, every record's Edits when last run, and each layer's Edits as far as it has gone
    private sealed class Run(IReadOnlyList<Edit> project)
    {
        public IReadOnlyList<Edit> Project => project;

        public ILookup<FormKey, AppliedEdit>? Edits { get; set; }

        public List<IReadOnlyList<AppliedEdit>> Outputs { get; } = [];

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

        public IProgress<RuntimeWork?> Progress => progress;

        // a new version only once the Edits of a record of a type the layer reads differ, so a change to other records leaves what it read be
        public long Version
        {
            get
            {
                var all = chain.Current;
                lock (_gate)
                {
                    if (_seen is null)
                    {
                        (_seen, field) = (all, 1);
                    }
                    else if (!ReferenceEquals(all, _seen))
                    {
                        var seen = _seen;
                        if (reads.Any(t => recordsOf(t).Any(r => !seen[r.FormKey].Select(e => e.Edit).SequenceEqual(all[r.FormKey].Select(e => e.Edit)))))
                        {
                            field++;
                        }
                        _seen = all;
                    }
                    return field;
                }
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
