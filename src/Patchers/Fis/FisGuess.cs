// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis;

/// <summary>The game's inventory category an item shows under, from its record type, as a FIS tab's <c>src</c> names it.</summary>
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
}
