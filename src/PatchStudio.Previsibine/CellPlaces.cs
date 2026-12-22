// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;

namespace PatchStudio.Previsibine;

/// <summary>Where the cells of a load order are.</summary>
internal static class CellPlaces
{
    /// <summary>Every cell with where its winning record puts it; null for an interior. An exterior off the grid has none and is left out.</summary>
    /// <param name="mods">The load order, lowest first.</param>
    /// <param name="links">Its link cache.</param>
    public static Dictionary<FormKey, PrevisPlace?> Of(IReadOnlyList<IFallout4ModGetter> mods, ILinkCache<IFallout4Mod, IFallout4ModGetter> links)
    {
        var places = new Dictionary<FormKey, PrevisPlace?>();
        foreach (var context in mods.SelectMany(m => m.EnumerateMajorRecordContexts<ICell, ICellGetter>(links)))
        {
            var cell = context.Record;
            if (cell.Flags.HasFlag(Cell.Flag.IsInteriorCell))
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
        }
        return places;
    }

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
