// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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
    private readonly HashSet<FormKey> _crossing;
    private readonly Func<IReadOnlySet<FormKey>, LayerMasks?, ReplayResult> _replay;
    // the crossing records replayed; null when there are none
    private readonly Lazy<ReplayResult?> _again;

    /// <param name="live">The replay of every enabled layer.</param>
    /// <param name="layers">The enabled layers kept, the lowest in game order; null for all of them.</param>
    /// <param name="gone">The records only layers left out create.</param>
    /// <param name="made">The records the layers kept create.</param>
    /// <param name="replay">Replays the layers kept for some records, with other masks when given.</param>
    public LayersBelow(
        ReplayResult live, IReadOnlySet<string>? layers, IReadOnlySet<FormKey> gone, IReadOnlySet<FormKey> made, Func<IReadOnlySet<FormKey>, LayerMasks?, ReplayResult> replay)
    {
        (_live, _layers, _gone, Made, _replay) = (live, layers, gone, made, replay);
        _crossing = layers is null ? [] : [.. live.State.Crossing.Where(k => !gone.Contains(k) && live.State.Outcomes[k].Crossings.Any(c => Keeps(c.Lower) && !Keeps(c.Upper)))];
        _again = new(() => _crossing.Count == 0 ? null : replay(_crossing, null));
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
    public IEnumerable<AppliedEdit> On(FormKey record)
    {
        if (_layers is null)
        {
            return _live.AllOn[record];
        }
        if (_gone.Contains(record))
        {
            return [];
        }
        var again = _again.Value;
        var exact = !_crossing.Contains(record) && (again is null || !again.State.Sources.ContainsKey(record))
            && !(_live.State.Sources.GetValueOrDefault(record) is { } sources && sources.Any(s => _crossing.Contains(s) || _gone.Contains(s)));
        if (exact)
        {
            return _live.AllOn[record].Where(e => Keeps(e.Origin.Own()?.Layer));
        }
        List<RecordOutcome> outcomes =
        [
            .. Sources(record, again).Select(s => Outcome(s, again)).OfType<RecordOutcome>().OrderBy(o => o.Order, RecordOrder.By(_live.Positions)),
        ];
        return outcomes.SelectMany(o => o.Edits).Concat(outcomes.SelectMany(o => o.Written.Select(w => w.Edit))).Where(e => e.Edit.Target == record);
    }

    /// <summary>The replay as the layers kept leave the records, with the live replay's rules, flags and dismissals; other records' Edits are left
    /// incomplete.</summary>
    public ReplayResult Of(IEnumerable<FormKey> records)
    {
        if (_layers is null)
        {
            return _live;
        }
        var again = _again.Value;
        var sources = records.SelectMany(r => Sources(r, again)).ToHashSet();
        var (state, _) = ReplayState.None.With(sources.ToDictionary(s => s, s => Outcome(s, again)), _live.Positions, _ => null);
        return new ReplayResult(state, _live.Rules, [], _live.Flags, null, _live.Positions, _live.Dismissed);
    }

    /// <summary>What the layers kept do to some records with other masks, replayed.</summary>
    public ReplayResult Masked(IReadOnlySet<FormKey> records, LayerMasks masks) => _replay(records, masks);

    // the records whose outcomes may hold Edits on the record, itself among them
    private IEnumerable<FormKey> Sources(FormKey record, ReplayResult? again) =>
        _gone.Contains(record)
            ? []
            : new[] { record }.Concat(_live.State.Sources.GetValueOrDefault(record) ?? []).Concat(again?.State.Sources.GetValueOrDefault(record) ?? [])
                .Where(s => !_gone.Contains(s)).Distinct();

    private RecordOutcome? Outcome(FormKey record, ReplayResult? again)
    {
        var live = _live.State.Outcomes.GetValueOrDefault(record);
        if (_crossing.Contains(record))
        {
            return again!.State.Outcomes.GetValueOrDefault(record) is { } replayed ? replayed with { Order = live!.Order } : null;
        }
        if (live is null || !live.Applied.Any(s => Keeps(s.Layer?.Id)))
        {
            return null;
        }
        var traits = live.TraitLayers.Where(t => Keeps(t.Value)).ToDictionary(t => t.Key, t => t.Value, StringComparer.Ordinal);
        return new RecordOutcome(
            live.Record, live.Order, [.. live.Edits.Where(e => Keeps(e.Origin.Own()?.Layer))], traits.ToDictionary(t => t.Key, t => live.Traits[t.Key], StringComparer.Ordinal),
            [.. live.Written.Where(w => Keeps(w.Layer.Id))], [.. live.Applied.Where(s => Keeps(s.Layer?.Id))], [])
        {
            Ops = [.. live.Ops.Where(o => Keeps(o.Layer))],
            TraitLayers = traits,
        };
    }
}
