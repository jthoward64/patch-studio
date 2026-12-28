// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Records.Previs;

/// <summary>Cells a plugin adds many references to that their precombined meshes were built without, though the game could combine them.</summary>
internal static class PrevisUncombined
{
    internal const int Least = 100;

    /// <summary>The plugins that made each cell's precombines, or that their maker loads over; none for a cell without.</summary>
    public static Dictionary<FormKey, HashSet<ModKey>> Known(IEnumerable<PrevisCell> cells, IReadOnlyDictionary<ModKey, PrevisPlugin> plugins) =>
        cells.Where(c => c.Versions[^1] is { Pcmb: not 0, References.Count: > 0 })
            .Select(c => (c.Cell, Maker: PrevisTomeRules.First(c, v => v.Pcmb == c.Versions[^1].Pcmb)))
            .ToDictionary(c => c.Cell, c => new HashSet<ModKey>([c.Maker, .. plugins.GetValueOrDefault(c.Maker)?.Masters ?? []]));

    public static IEnumerable<PrevisFault> Of(PrevisLoad load)
    {
        var combined = load.Cells.ToDictionary(c => c.Cell, c => c.Versions[^1].References.Select(r => r.Reference).ToHashSet());
        // what is combined somewhere has a model the game combines
        var bases = combined.Values.SelectMany(c => c).Select(r => load.References.GetValueOrDefault(r)?[^1].Base).OfType<FormKey>().ToHashSet();
        return load.Added.GroupBy(a => a.Reference).Select(g => g.Last())
            .Where(a => a.Free && bases.Contains(a.Base) && load.Combinable.Contains(a.Base) && !combined[a.Cell].Contains(a.Reference))
            .CountBy(a => (a.Cell, Plugin: a.Reference.ModKey))
            .Where(c => c.Value >= Least)
            .Select(c => new PrevisFault(c.Key.Cell, PrevisFaultKind.Uncombined, c.Key.Plugin, Count: c.Value));
    }
}
