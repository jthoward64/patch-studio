// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Records.Previs;

/// <summary>The faults of cells' previs against the precombines and landscape it was built from. Which tome a cell uses and which list of references stays
/// in force follow the game's code (1404c2780, 1402762b0); when a tome no longer fits its cluster, modkit21's
/// check (e02a2e3, crates/previs/src/detect.rs).</summary>
internal static class PrevisTomeRules
{
    // the marker written where a cell's previs has no references, as the game skips an empty list
    private static readonly FormKey Placeholder = new(ModKey.FromFileName("Fallout4.esm"), 0x1C26C2);

    // the forms below it are the game's own, whose bases are markers of the editor
    private const uint FirstOwnId = 0x800;

    public static IEnumerable<PrevisFault> Of(PrevisLoad load)
    {
        var used = load.Cells.Where(c => c.Versions[^1] is { NoPreVis: false, Visi: not 0 } && load.Plugins.GetValueOrDefault(c.Cell.ModKey)?.Light is not true);
        return used.GroupBy(c => PrevisTomePath.Of(c.Cell, Centre(c)), StringComparer.OrdinalIgnoreCase).SelectMany(g => Cluster(load, g.Key, [.. g]));
    }

    // it stays until an override has one
    private static FormKey Centre(PrevisCell cell) => cell.Versions.LastOrDefault(v => !v.Partial && v.Centre is not null)?.Centre ?? cell.Cell;

    private static IEnumerable<PrevisFault> Cluster(PrevisLoad load, string path, IReadOnlyList<PrevisCell> cells)
    {
        if (load.File(path) is not { } tome)
        {
            return cells.Where(Needed).Select(c => new PrevisFault(c.Cell, PrevisFaultKind.PrevisMissing, First(c, v => v.Visi == c.Versions[^1].Visi), Mesh: path));
        }
        bool Gives(PrevisCellVersion version) => load.From(version.Plugin, tome.Folder);
        var made = cells.SelectMany(c => c.Versions).Where(v => !v.Partial && v.Visi != 0 && Gives(v)).ToList();
        if (made.Count == 0)
        {
            return [];
        }
        var makers = made.Select(v => v.Plugin).ToHashSet();
        bool Knew(ModKey plugin) => makers.Contains(plugin) || makers.Any(m => load.Plugins.GetValueOrDefault(m)?.Masters.Contains(plugin) is true);
        return cells.SelectMany(c => Cell(load, c, made.Max(v => v.Visi), tome.Folder, Knew));
    }

    private static bool Needed(PrevisCell cell) =>
        cell.Versions[^1] is var winner && ((winner.Pcmb != 0 && winner.References.Count > 0) || winner.Previs.Any(r => r != Placeholder));

    /// <summary>The plugin that brought in what the winner has.</summary>
    internal static ModKey First(PrevisCell cell, Func<PrevisCellVersion, bool> alike) => cell.Versions.Reverse().Where(v => !v.Partial).TakeWhile(alike).Last().Plugin;

    private static IEnumerable<PrevisFault> Cell(PrevisLoad load, PrevisCell cell, ushort visi, string folder, Func<ModKey, bool> knew)
    {
        var winner = cell.Versions[^1];
        var combined = winner.Pcmb != 0 && winner.References.Count > 0;
        if (combined && winner.Pcmb > visi)
        {
            yield return new(cell.Cell, PrevisFaultKind.PrevisOlder, First(cell, v => v.Pcmb == winner.Pcmb));
        }
        else if (combined && PrecombinesFrom(load, cell) is { } maker && !knew(maker))
        {
            yield return new(cell.Cell, PrevisFaultKind.PrevisForOther, maker);
        }
        if (cell.Versions.LastOrDefault(v => v.Land is not null) is { Land: { } land } holder && PrevisRules.Fresh(land.Date, visi)
            && !load.From(holder.Plugin, folder) && !knew(holder.Plugin))
        {
            yield return new(cell.Cell, PrevisFaultKind.LandAfterPrevis, holder.Plugin, land.Record);
        }
        if (load.From(winner.Plugin, folder) && Below(cell) is { } below
            && FromBelow(cell).Except(winner.References.Select(r => r.Reference)).FirstOrDefault(r => Found(load, below.Plugin, r) && Seen(load, cell, r)) is { IsNull: false } left)
        {
            yield return new(cell.Cell, PrevisFaultKind.PrevisFromBelow, winner.Plugin, left);
        }
    }

    /// <summary>The references an earlier plugin's previs lists that stay in force under a cell's empty list.</summary>
    public static IEnumerable<FormKey> FromBelow(PrevisCell cell) => Below(cell)?.Previs.Where(r => r != Placeholder) ?? [];

    private static PrevisCellVersion? Below(PrevisCell cell) =>
        cell.Versions[^1] is { Previs.Count: 0, Visi: not 0, NoPreVis: false } winner
        && cell.Versions.LastOrDefault(v => !v.Partial && v.Previs.Count > 0) is { } below && below.Visi != winner.Visi ? below : null;

    // the list's ids are looked up as its plugin writes them, by its own masters
    private static bool Found(PrevisLoad load, ModKey plugin, FormKey reference) =>
        load.Plugins.GetValueOrDefault(plugin) is { } lister && load.Plugins.GetValueOrDefault(reference.ModKey)?.Index is { } index
        && index == (reference.ModKey == plugin ? lister.Masters.Count : lister.Masters.ToList().IndexOf(reference.ModKey));

    private static bool Seen(PrevisLoad load, PrevisCell cell, FormKey reference) =>
        load.References.TryGetValue(reference, out var versions) && versions[^1] is { Deleted: false, Disabled: false } placed
        && (placed.Home == cell.Cell || (cell.World is not null && placed.Persistent && PrevisRules.InGrid(placed.Position, cell.Grid)))
        && placed.Base.ID >= FirstOwnId;

    // the plugin of the mod installing the cell's meshes; null when they are missing, come from several mods or none of its plugins overrides the cell
    private static ModKey? PrecombinesFrom(PrevisLoad load, PrevisCell cell)
    {
        var folders = cell.Versions[^1].Meshes.Select(m => load.File(PrevisMeshPath.Of(cell.Cell, m))?.Folder).Distinct().ToList();
        return folders is [{ } folder] ? cell.Versions.LastOrDefault(v => !v.Partial && v.Pcmb != 0 && load.From(v.Plugin, folder))?.Plugin : null;
    }
}
