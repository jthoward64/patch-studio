// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kid;

internal static class KidTypes
{
    // KID matches its type names exactly and case-sensitively; any other name leaves the line ignored
    private static readonly Dictionary<string, string> ByRecordType = new(StringComparer.Ordinal)
    {
        ["Armor"] = "Armor",
        ["Weapon"] = "Weapon",
        ["Ammunition"] = "Ammo",
        ["MagicEffect"] = "Magic Effect",
        ["Ingestible"] = "Potion",
        ["Scroll"] = "Scroll",
        ["Location"] = "Location",
        ["Ingredient"] = "Ingredient",
        ["Book"] = "Book",
        ["MiscItem"] = "Misc Item",
        ["Key"] = "Key",
        ["SoulGem"] = "Soul Gem",
        ["Spell"] = "Spell",
        ["Activator"] = "Activator",
        ["Flora"] = "Flora",
        ["Furniture"] = "Furniture",
        ["Race"] = "Race",
        ["TalkingActivator"] = "Talking Activator",
        ["ObjectEffect"] = "Enchantment",
    };

    private static readonly Dictionary<string, string> ByKidName = ByRecordType.ToDictionary(p => p.Value, p => p.Key, StringComparer.Ordinal);

    /// <summary>KID's name for a record type; null when KID cannot distribute to it.</summary>
    public static string? Of(string recordType) => ByRecordType.GetValueOrDefault(recordType);

    /// <summary>The record type a KID type name means; null for a name KID ignores.</summary>
    public static string? RecordType(string kidName) => ByKidName.GetValueOrDefault(kidName);
}
