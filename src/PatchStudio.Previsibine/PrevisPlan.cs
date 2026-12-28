// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>The cells of a run, and the cells asked for that it cannot build.</summary>
/// <param name="Jobs">The cells it reads, those asked for first.</param>
/// <param name="Dropped">The cells asked for that are left as they are: one it reads names a form no installed plugin has, or the cluster has no
/// centre cell.</param>
public sealed record PrevisPlan(IReadOnlyList<PrevisJob> Jobs, IReadOnlyList<FormKey> Dropped)
{
    /// <summary>Which cells of a run each asked for cell takes, and what is built of each.</summary>
    /// <param name="wanted">The cells asked for.</param>
    /// <param name="places">Every cell of the load order with where it is; null for an interior.</param>
    /// <param name="unnamed">Whether a cell names a form the written plugin cannot have as a master.</param>
    public static PrevisPlan Of(IEnumerable<FormKey> wanted, IReadOnlyDictionary<FormKey, PrevisPlace?> places, Func<FormKey, bool> unnamed)
    {
        ArgumentNullException.ThrowIfNull(wanted);
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(unnamed);
        var grid = places.Where(p => p.Value is not null).ToDictionary(p => p.Value!, p => p.Key);
        var asked = wanted.Distinct().OrderBy(k => k.ModKey.FileName.String, StringComparer.OrdinalIgnoreCase).ThenBy(k => k.ID).ToList();
        var reads = asked.ToDictionary(k => k, k => Reads(k, places, grid));
        var unnamedCells = reads.Values.OfType<IReadOnlyList<FormKey>>().SelectMany(r => r).Distinct().Where(unnamed).ToHashSet();
        var kept = asked.Where(k => reads[k] is { } read && !read.Any(unnamedCells.Contains)).ToList();
        return new([.. JobsOf(kept, places, grid)], [.. asked.Except(kept)]);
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

    private static IEnumerable<PrevisJob> JobsOf(IReadOnlyList<FormKey> kept, IReadOnlyDictionary<FormKey, PrevisPlace?> places, Dictionary<PrevisPlace, FormKey> grid)
    {
        var order = new List<FormKey>();
        var flags = new Dictionary<FormKey, (bool Precombine, bool Previs)>();
        void Mark(FormKey cell, bool precombine, bool previs)
        {
            if (!flags.TryGetValue(cell, out var was))
            {
                order.Add(cell);
            }
            flags[cell] = (was.Precombine || precombine, was.Previs || previs);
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
        return order.Select(c => new PrevisJob(c, flags[c].Precombine, flags[c].Previs));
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
