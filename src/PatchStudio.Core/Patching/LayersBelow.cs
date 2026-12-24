// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Immutable;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>The records as the enabled layers up to a point in game order leave them, read off the live replay.</summary>
/// <remarks>
/// A record's outcome below the point is the live one less what the layers above add, but where a layer above took out a Trait one below applied, or
/// two layers' Traits expand together; only those records are replayed again, once, whatever is asked.
/// </remarks>
internal sealed class LayersBelow
{
    private readonly ReplayResult _live;
    // null for every enabled layer
    private readonly IReadOnlySet<string>? _layers;
    private readonly IReadOnlySet<FormKey> _gone;
    private readonly ImmutableHashSet<FormKey> _crossing;
    private readonly Func<IReadOnlySet<FormKey>, LayerMasks?, ReplayResult> _replay;
    // the crossing records' outcomes below; null when there are none
    private Lazy<Again?> _again;
    // the same layers below for the replay before, whose crossing records' outcomes are kept where the change did not touch them, waited for if still
    // being worked out; dropped once read
    private LayersBelow? _before;
    // set once the crossing records' outcomes are being worked out, after which nothing here holds the layers below before
    private volatile bool _started;

    /// <param name="live">The replay of every enabled layer.</param>
    /// <param name="layers">The enabled layers kept, the lowest in game order; null for all of them.</param>
    /// <param name="gone">The records only layers left out create.</param>
    /// <param name="made">The records the layers kept create.</param>
    /// <param name="replay">Replays the layers kept for some records, with other masks when given.</param>
    /// <param name="before">The same layers below for the replay <paramref name="live"/> followed, its <see cref="ReplayResult.Changed"/> relative to it;
    /// null for none.</param>
    public LayersBelow(
        ReplayResult live, IReadOnlySet<string>? layers, IReadOnlySet<FormKey> gone, IReadOnlySet<FormKey> made, Func<IReadOnlySet<FormKey>, LayerMasks?, ReplayResult> replay,
        LayersBelow? before = null)
    {
        (_live, _layers, _gone, Made, _replay) = (live, layers, gone, made, replay);
        // a record's crossings change only with its outcome, so those the change did not touch cross as before
        var follows = before is not null && live.Changed is not null && before._gone.SetEquals(gone);
        _crossing = layers is null ? []
            : follows ? before!._crossing.Except(live.Changed!).Union(live.Changed!.Where(Crosses))
            : [.. live.State.Crossing.Where(Crosses)];
        // one whose outcomes were never asked for is not followed on from, so a run of them is not held one by the next
        _before = follows && before!._started ? before : null;
        _again = new(Replayed);
    }

    /// <summary>Works out now what the first read would otherwise wait for.</summary>
    public void Warm()
    {
        if (_layers is not null)
        {
            _ = ReplayedNow();
            _ = _live.AllOn;
            _ = Differing;
        }
    }

    /// <summary>Whether every enabled layer is kept, so the live replay is the answer.</summary>
    public bool Whole => _layers is null;

    /// <summary>The records the layers kept create.</summary>
    public IReadOnlySet<FormKey> Made { get; }

    /// <summary>Whether the record is there below the point: not one only layers above it create.</summary>
    public bool Has(FormKey record) => !_gone.Contains(record);

    /// <summary>Whether the layer is among those kept.</summary>
    public bool Keeps(string? layer) => _layers is null || (layer is not null && _layers.Contains(layer));

    /// <summary>The Edits on the record, a plugin's before those frameworks apply, as <see cref="ReplayResult.AllOn"/> has them.</summary>
    public IEnumerable<AppliedEdit> On(FormKey record) => On(record, written: true);

    /// <summary>The Edits a plugin makes on each record, as <see cref="ReplayResult.EditsOn"/> has them: the same lookup each time, which frameworks
    /// reading records run on.</summary>
    public ILookup<FormKey, AppliedEdit> EditsOn => _layers is null ? _live.EditsOn : field ??= new PluginEdits(this);

    /// <summary>The records whose plugin Edits below differ from the live replay's, and those only layers above make.</summary>
    public IReadOnlySet<FormKey> Differing => field ??= _layers is null ? [] : Differs();

    private HashSet<FormKey> Differs()
    {
        var again = ReplayedNow();
        HashSet<FormKey> differing = [.. _gone, .. _crossing, .. again?.Sources.Keys ?? []];
        foreach (var on in _live.AllOn)
        {
            if (on.Any(e => e.Origin.Own()?.Layer is { } layer && !Keeps(layer)))
            {
                differing.Add(on.Key);
            }
        }
        return differing;
    }

    private IEnumerable<AppliedEdit> On(FormKey record, bool written)
    {
        if (_layers is null)
        {
            return written ? _live.AllOn[record] : _live.EditsOn[record];
        }
        if (_gone.Contains(record))
        {
            return [];
        }
        var again = ReplayedNow();
        var exact = !_crossing.Contains(record) && (again is null || !again.Sources.ContainsKey(record))
            && !(_live.State.Sources.GetValueOrDefault(record) is { } sources && sources.Any(s => _crossing.Contains(s) || _gone.Contains(s)));
        if (exact)
        {
            return (written ? _live.AllOn[record] : _live.EditsOn[record]).Where(e => Keeps(e.Origin.Own()?.Layer));
        }
        List<RecordOutcome> outcomes =
        [
            .. Sources(record, again).Select(s => Outcome(s, again)).OfType<RecordOutcome>().OrderBy(o => o.Order, RecordOrder.By(_live.Positions)),
        ];
        return StepOrder.On(outcomes, record, _live.Positions).Concat(written ? StepOrder.WrittenOn(outcomes, record, _live.Positions).Select(w => w.Edit) : []);
    }

    // the plugin Edits below by record, worked out as each record is asked for
    private sealed class PluginEdits(LayersBelow below) : ILookup<FormKey, AppliedEdit>
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<FormKey, IReadOnlyList<AppliedEdit>> _on = new();

        public IEnumerable<AppliedEdit> this[FormKey key] => _on.GetOrAdd(key, k => [.. below.On(k, written: false)]);

        public int Count => Keys().Count();

        public bool Contains(FormKey key) => this[key].Any();

        // every record with plugin Edits below: those the live replay has, and those only a record replayed again reaches
        public IEnumerator<IGrouping<FormKey, AppliedEdit>> GetEnumerator() => Keys().SelectMany(k => this[k].GroupBy(_ => k)).GetEnumerator();

        private IEnumerable<FormKey> Keys() =>
            below._live.EditsOn.Select(g => g.Key).Concat(below.ReplayedNow()?.Sources.Keys ?? []).Concat(below.ReplayedNow()?.Outcomes.Keys ?? []).Distinct().Where(k => this[k].Any());

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Every Edit the layers kept make, record by record in the live replay's order, a plugin's before those frameworks apply, as
    /// <see cref="ReplayResult.All"/> has them.</summary>
    public IEnumerable<AppliedEdit> All()
    {
        if (_layers is null)
        {
            return _live.All;
        }
        var again = ReplayedNow();
        List<RecordOutcome> outcomes =
            [.. _live.State.Ordered(_live.Positions).Where(o => !_gone.Contains(o.Record.FormKey)).Select(o => Outcome(o.Record.FormKey, again)).OfType<RecordOutcome>()];
        bool Shared(FormKey record) => _live.State.Sources.ContainsKey(record) || (again?.Sources.ContainsKey(record) ?? false);
        return StepOrder.All(outcomes, Shared, _live.Positions).Concat(StepOrder.AllWritten(outcomes, Shared, _live.Positions).Select(w => w.Edit));
    }

    /// <summary>The replay as the layers kept leave the records, with the live replay's rules, flags and dismissals; other records' Edits are left
    /// incomplete.</summary>
    public ReplayResult Of(IEnumerable<FormKey> records)
    {
        if (_layers is null)
        {
            return _live;
        }
        var again = ReplayedNow();
        var sources = records.SelectMany(r => Sources(r, again)).ToHashSet();
        var (state, _) = ReplayState.None.With(sources.ToDictionary(s => s, s => Outcome(s, again)), _live.Positions, _ => null);
        return new ReplayResult(state, _live.Rules, [], null, _live.Positions) { Listing = _live.Listing };
    }

    /// <summary>What the layers kept do to some records with other masks, replayed.</summary>
    public ReplayResult Masked(IReadOnlySet<FormKey> records, LayerMasks masks) => _replay(records, masks);

    // the records whose outcomes may hold Edits on the record, itself among them
    private IEnumerable<FormKey> Sources(FormKey record, Again? again) =>
        _gone.Contains(record)
            ? []
            : new[] { record }.Concat(_live.State.Sources.GetValueOrDefault(record) ?? []).Concat(again?.Sources.GetValueOrDefault(record) ?? [])
                .Where(s => !_gone.Contains(s)).Distinct();

    private RecordOutcome? Outcome(FormKey record, Again? again)
    {
        var live = _live.State.Outcomes.GetValueOrDefault(record);
        if (_crossing.Contains(record))
        {
            return again!.Outcomes.GetValueOrDefault(record) is { } replayed ? replayed with { Order = live!.Order } : null;
        }
        if (live is null || !live.Applied.Any(s => Keeps(s.Layer?.Id)))
        {
            return null;
        }
        var traits = live.TraitLayers.Where(t => Keeps(t.Value)).ToDictionary(t => t.Key, t => t.Value, StringComparer.Ordinal);
        List<(AppliedEdit Edit, ReplayStep Step)> edits = [.. live.Edits.Zip(live.EditSteps).Where(e => Keeps(e.First.Origin.Own()?.Layer))];
        return new RecordOutcome(
            live.Record, live.Order, [.. edits.Select(e => e.Edit)], traits.ToDictionary(t => t.Key, t => live.Traits[t.Key], StringComparer.Ordinal),
            [.. live.Written.Where(w => Keeps(w.Layer.Id))], [.. live.Applied.Where(s => Keeps(s.Layer?.Id))], [])
        {
            EditSteps = [.. edits.Select(e => e.Step)],
            WrittenSteps = [.. live.Written.Zip(live.WrittenSteps).Where(w => Keeps(w.First.Layer.Id)).Select(w => w.Second)],
            Ops = [.. live.Ops.Where(o => Keeps(o.Layer))],
            TraitLayers = traits,
        };
    }

    private bool Crosses(FormKey record) =>
        !_gone.Contains(record) && _live.State.Outcomes.GetValueOrDefault(record) is { Crossings.Count: > 0 } outcome && outcome.Crossings.Any(c => Keeps(c.Lower) && !Keeps(c.Upper));

    // the crossing records' outcomes below, worked out again when asked after a failure
    private Again? ReplayedNow()
    {
        var again = Volatile.Read(ref _again);
        try
        {
            return again.Value;
        }
        catch (Exception)
        {
            Interlocked.CompareExchange(ref _again, new(Replayed), again);
            throw;
        }
    }

    // the crossing records' outcomes kept from before where the change did not touch them, the others replayed
    private Again? Replayed()
    {
        _started = true;
        var before = Interlocked.Exchange(ref _before, null)?.ReplayedNow();
        var (outcomes, sources) = before is null ? (ImmutableDictionary<FormKey, RecordOutcome?>.Empty, ImmutableDictionary<FormKey, ImmutableHashSet<FormKey>>.Empty) : (before.Outcomes, before.Sources);
        // the records whose outcomes before no longer hold: those the change touched and those no longer crossing, which only it can have touched
        var stale = before is null ? [] : _live.Changed!.Where(outcomes.ContainsKey).ToList();
        foreach (var record in stale)
        {
            sources = Reaching(sources, record, outcomes[record], (from, r) => from.Remove(r));
            outcomes = outcomes.Remove(record);
        }
        HashSet<FormKey> again = [.. _crossing.Where(k => !outcomes.ContainsKey(k))];
        if (again.Count > 0)
        {
            var replayed = _replay(again, null);
            // the layers kept are the lowest, so a step replayed stands where the live one does
            ReplayStep[] steps = [.. _live.Positions.OrderBy(p => p.Value).Select(p => p.Key)];
            IReadOnlyList<ReplayStep> Live(IReadOnlyList<ReplayStep> made) => [.. made.Select(s => steps[replayed.Positions[s]])];
            foreach (var record in again)
            {
                var outcome = replayed.State.Outcomes.GetValueOrDefault(record) is { } made
                    ? made with { EditSteps = Live(made.EditSteps), WrittenSteps = Live(made.WrittenSteps) } : null;
                outcomes = outcomes.SetItem(record, outcome);
                sources = Reaching(sources, record, outcome, (from, r) => from.Add(r));
            }
        }
        return outcomes.IsEmpty ? null : new Again(outcomes, sources);
    }

    // the record noted among, or taken out of, the sources of each other record its outcome's Edits reach
    private static ImmutableDictionary<FormKey, ImmutableHashSet<FormKey>> Reaching(
        ImmutableDictionary<FormKey, ImmutableHashSet<FormKey>> sources, FormKey record, RecordOutcome? outcome, Func<ImmutableHashSet<FormKey>, FormKey, ImmutableHashSet<FormKey>> change)
    {
        foreach (var target in (outcome?.Edits ?? []).Concat(outcome?.Written.Select(w => w.Edit) ?? []).Select(e => e.Edit.Target).Where(t => t != record).Distinct())
        {
            var from = change(sources.GetValueOrDefault(target, []), record);
            sources = from.IsEmpty ? sources.Remove(target) : sources.SetItem(target, from);
        }
        return sources;
    }

    // each crossing record's outcome below, and the crossing records whose Edits reach each other record
    private sealed record Again(ImmutableDictionary<FormKey, RecordOutcome?> Outcomes, ImmutableDictionary<FormKey, ImmutableHashSet<FormKey>> Sources);
}
