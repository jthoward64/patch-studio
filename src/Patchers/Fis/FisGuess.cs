// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis;

/// <summary>The container tab FallUI would show an item under, from its record type.</summary>
/// <remarks>
/// A tab's <c>src</c> names the game's own inventory categories, which this approximates: scrap is a misc item with
/// components, and books, keys and holotapes are misc.
/// </remarks>
internal static class FisGuess
{
    public static string? Category(IRecordContext record) => record.RecordType switch
    {
        "Weapon" => "WEAPONS",
        "Armor" => "APPAREL",
        "Ingestible" => "AID",
        "Ammunition" => "AMMO",
        "MiscItem" when record.Record is IMiscItemGetter { Components.Count: > 0 } => "JUNK",
        "MiscItem" or "Book" or "Key" or "Holotape" => "MISC",
        _ => null,
    };

    /// <summary>The first tab, in menu order, that shows the record's category and holds taggroups.</summary>
    public static FisTab? Tab(IRecordContext record, IEnumerable<FisTab> tabs) =>
        Category(record) is { } category ? tabs.FirstOrDefault(t => t.Groups.Count > 0 && t.Sources.Contains(category)) : null;
}
