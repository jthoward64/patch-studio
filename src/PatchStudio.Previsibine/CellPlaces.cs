// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;

namespace PatchStudio.Previsibine;

/// <summary>Finds the cells of a load order.</summary>
internal static class CellPlaces
{
    private const uint Partial = 0x4000;
    private const uint NoPrevis = 0x80;

    /// <summary>Every cell but those deleted, exteriors off the grid, those of worldspaces' persistent references, and all but the last at one place.</summary>
    /// <param name="mods">The load order, lowest first.</param>
    /// <param name="links">Its link cache.</param>
    public static LoadedCells Of(IReadOnlyList<IFallout4ModGetter> mods, ILinkCache<IFallout4Mod, IFallout4ModGetter> links)
    {
        var places = new Dictionary<FormKey, PrevisPlace?>();
        var flagged = new HashSet<FormKey>();
        // their record says 0, 0, where another cell is
        var tops = mods.SelectMany(m => m.Worldspaces).Select(w => w.TopCell?.FormKey).OfType<FormKey>().ToHashSet();
        foreach (var context in mods.SelectMany(m => m.EnumerateMajorRecordContexts<ICell, ICellGetter>(links)))
        {
            var cell = context.Record;
            if (IsPartial(cell) || tops.Contains(cell.FormKey))
            {
                continue;
            }
            if (cell.IsDeleted)
            {
                places.Remove(cell.FormKey);
            }
            else if (cell.Flags.HasFlag(Cell.Flag.IsInteriorCell))
            {
                places[cell.FormKey] = null;
            }
            else if (cell.Grid is { } grid && WorldOf(context) is { } world)
            {
                places[cell.FormKey] = new PrevisPlace(world, grid.Point.X, grid.Point.Y);
            }
            else
            {
                places.Remove(cell.FormKey);
            }
            _ = ((uint)cell.MajorRecordFlagsRaw & NoPrevis) != 0 ? flagged.Add(cell.FormKey) : flagged.Remove(cell.FormKey);
        }
        foreach (var hidden in places.Where(p => p.Value is not null).GroupBy(p => p.Value).SelectMany(g => g.SkipLast(1)).Select(p => p.Key).ToList())
        {
            places.Remove(hidden);
        }
        var light = mods.Where(m => m.ModKey.Type == ModType.Light || m.ModHeader.Flags.HasFlag(Fallout4ModHeader.HeaderFlag.Small)).Select(m => m.ModKey).ToHashSet();
        var limits = places.Keys
            .Select(c => (Cell: c, Limits: (flagged.Contains(c) ? PrevisLimits.NoPrevis : 0) | (light.Contains(c.ModKey) ? PrevisLimits.Light : 0)))
            .Where(c => c.Limits != PrevisLimits.None);
        return new(places, limits.ToDictionary(c => c.Cell, c => c.Limits));
    }

    /// <summary>Whether the game takes only the references of this version of a cell, none of its fields.</summary>
    public static bool IsPartial(ICellGetter cell) => ((uint)cell.MajorRecordFlagsRaw & Partial) != 0;

    /// <summary>The cells a plugin holds, those of its worldspaces' persistent references included.</summary>
    public static IEnumerable<ICellGetter> In(IFallout4ModGetter mod) =>
        mod.Cells.Records.SelectMany(b => b.SubBlocks).SelectMany(s => s.Cells).Concat(mod.Worldspaces.SelectMany(w => WorldIndex.Cells(w).Concat(w.TopCell is { } top ? [top] : [])));

    /// <summary>The worldspace a cell sits in; null for none.</summary>
    public static FormKey? WorldOf(IModContext context)
    {
        var parent = context.Parent;
        while (parent is not null && parent.Record is not IWorldspaceGetter)
        {
            parent = parent.Parent;
        }
        return (parent?.Record as IWorldspaceGetter)?.FormKey;
    }
}
