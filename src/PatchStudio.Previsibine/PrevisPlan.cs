// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>The cells of a run, and the cells asked for that it cannot build.</summary>
/// <param name="Jobs">The cells it reads, those asked for first.</param>
/// <param name="Skipped">The cells asked for that are left as they are, each with the plugins outside the load order whose records the cells it reads
/// use; none for one whose cluster has no centre.</param>
/// <param name="Unusable">The cells asked for whose files the game would not find: a light plugin adds them or the centre of their cluster.</param>
public sealed record PrevisPlan(IReadOnlyList<PrevisJob> Jobs, IReadOnlyDictionary<FormKey, IReadOnlyList<ModKey>> Skipped, IReadOnlyList<FormKey> Unusable)
{
    /// <summary>Which cells of a run each asked for cell takes, and what is built of each.</summary>
    /// <param name="wanted">The cells asked for.</param>
    /// <param name="places">Every cell of the load order with where it is; null for an interior.</param>
    /// <param name="limits">The cells whose files the game would not all use.</param>
    /// <param name="missing">The plugins outside the load order whose forms a cell names.</param>
    public static PrevisPlan Of(
        IEnumerable<FormKey> wanted, IReadOnlyDictionary<FormKey, PrevisPlace?> places, IReadOnlyDictionary<FormKey, PrevisLimits> limits, Func<FormKey, IEnumerable<ModKey>> missing)
    {
        ArgumentNullException.ThrowIfNull(wanted);
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(missing);
        var grid = places.Where(p => p.Value is not null).ToDictionary(p => p.Value!, p => p.Key);
        bool IsLight(FormKey cell) => limits.GetValueOrDefault(cell).HasFlag(PrevisLimits.Light);
        var unusable = wanted.Distinct().ToLookup(k => places.GetValueOrDefault(k) is { } place ? grid.TryGetValue(Centre(place), out var centre) && IsLight(centre) : IsLight(k));
        var asked = unusable[false].OrderBy(k => k.ModKey.FileName.String, StringComparer.OrdinalIgnoreCase).ThenBy(k => k.ID).ToList();
        var reads = asked.ToDictionary(k => k, k => Reads(k, places, grid));
        var missed = reads.Values.OfType<IReadOnlyList<FormKey>>().SelectMany(r => r).Distinct().ToDictionary(c => c, c => missing(c).ToList());
        var kept = asked.Where(k => reads[k] is { } read && read.All(c => missed[c].Count == 0)).ToList();
        return new([.. JobsOf(kept, places, limits, grid)], asked.Except(kept).ToDictionary(k => k, k => (IReadOnlyList<ModKey>)[.. (reads[k] ?? []).SelectMany(c => missed[c]).Distinct()]), [.. unusable[true]]);
    }

    // previsibine reads a cluster from its cells and the ring around them
    private const int Around = 2;

    private static IReadOnlyList<FormKey>? Reads(FormKey cell, IReadOnlyDictionary<FormKey, PrevisPlace?> places, Dictionary<PrevisPlace, FormKey> grid)
    {
        if (places.GetValueOrDefault(cell) is not { } place)
        {
            return [cell];
        }
        var centre = Centre(place);
        return grid.ContainsKey(centre) ? [.. Near(centre, Around, grid)] : null;
    }

    private static IEnumerable<PrevisJob> JobsOf(IReadOnlyList<FormKey> kept, IReadOnlyDictionary<FormKey, PrevisPlace?> places, IReadOnlyDictionary<FormKey, PrevisLimits> limits,
        Dictionary<PrevisPlace, FormKey> grid)
    {
        var order = new List<FormKey>();
        var flags = new Dictionary<FormKey, (bool Precombine, bool Previs)>();
        void Mark(FormKey cell, bool precombine, bool previs)
        {
            if (!flags.TryGetValue(cell, out var was))
            {
                order.Add(cell);
            }
            var limit = limits.GetValueOrDefault(cell);
            flags[cell] = (was.Precombine || (precombine && !limit.HasFlag(PrevisLimits.Light)), was.Previs || (previs && !limit.HasFlag(PrevisLimits.NoPrevis)));
        }
        foreach (var cell in kept)
        {
            Mark(cell, precombine: true, previs: true);
        }
        foreach (var place in kept.Select(k => places.GetValueOrDefault(k)).OfType<PrevisPlace>())
        {
            var centre = Centre(place);
            foreach (var near in Near(centre, 1, grid))
            {
                Mark(near, precombine: false, previs: true);
            }
            foreach (var near in Near(centre, Around, grid))
            {
                Mark(near, precombine: false, previs: false);
            }
        }
        // the shared geometry is laid out in this order, which pvb takes too, so the files of both can be compared
        return order.OrderBy(c => places.GetValueOrDefault(c) is { } at ? (at.World.ToString(), at.Y, at.X) : ("", 0, 0))
            .Select(c => new PrevisJob(c, flags[c].Precombine, flags[c].Previs));
    }

    private static IEnumerable<FormKey> Near(PrevisPlace centre, int reach, Dictionary<PrevisPlace, FormKey> grid)
    {
        for (var y = centre.Y - reach; y <= centre.Y + reach; y++)
        {
            for (var x = centre.X - reach; x <= centre.X + reach; x++)
            {
                if (grid.TryGetValue(centre with { X = x, Y = y }, out var cell))
                {
                    yield return cell;
                }
            }
        }
    }

    /// <summary>The centre of the 3x3 cluster a cell is in, as the game groups them.</summary>
    private static PrevisPlace Centre(PrevisPlace place) => place with { X = (int)Math.Floor((place.X + 1) / 3d) * 3, Y = (int)Math.Floor((place.Y + 1) / 3d) * 3 };
}
