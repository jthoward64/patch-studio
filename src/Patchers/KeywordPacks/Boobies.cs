// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>B.O.O.B.I.E.S's keywords, which its KID files create and its InventoryInjector rules give icons to.</summary>
internal static class Boobies
{
    private const string Name = "B.O.O.B.I.E.S";

    private const string Plugin = "BOOBIES_ImmersiveIcons.esp";

    // each also as a light and a heavy armor piece
    private static readonly string[] WeightedParts =
    [
        "Abs", "Accessories", "Armlets", "Bandolier", "Belt", "Bikini", "Bra", "Choker", "Cloak", "Cuisse", "Earrings", "Ears", "Eyemask",
        "Facemask", "Fullmask", "Greaves", "Hat", "HeadGear", "Horns", "Panties", "Pauldron", "Piercing", "Pouch", "Rose", "Scarf", "ShoulderPad",
        "Skirt", "SpineGuard", "Sternum", "Stockings", "Tail", "Tasset", "Tattoo", "Trousers", "Underwear",
    ];

    private static readonly string[] Parts = ["AccessoriesBook", "AccessoriesStamina", "DragonMask", "Lantern", "PouchPotion", "PouchStamina", "Ring", "TypeCompass", "TypeMap"];

    private static readonly string[] WeaponTypes =
    [
        "BladeStaff", "Claws", "GiantBlade", "Glaive", "Gun", "Halberd", "Javelin", "Katana", "Knuckles", "Lance", "Nodachi", "Pike", "Quarterstaff",
        "Rapier", "Saber", "Scythe", "Spear", "Tanto", "Trident", "TwinSword", "Twinblade", "Wakizashi", "Whip",
    ];

    private static readonly string[] BookTypes =
    [
        "Crafting", "Journal", "Map", "Missive", "Recipe", "SpellAlteration", "SpellConjuration", "SpellDestruction", "SpellIllusion", "SpellNecrom",
        "SpellRestoration",
    ];

    // the word after Boobies
    private static readonly IReadOnlyDictionary<string, string> Words = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Armor"] = Strings.WordArmor,
        ["Weap"] = Strings.WordWeapon,
        ["Book"] = Strings.WordBook,
    };

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        Family("BoobiesArmor", ItemTypes.Armor, [.. WeightedParts.SelectMany(p => new[] { p, $"{p}Light", $"{p}Heavy" }), .. Parts]),
        Family("BoobiesWeapType", ItemTypes.Weapon, WeaponTypes),
        Family("BoobiesBookType", new HashSet<string> { "Book" }, BookTypes),
    ];

    private static KeywordFamily Family(string prefix, IReadOnlySet<string> recordTypes, IEnumerable<string> names) =>
        new(Name, prefix, recordTypes, Group: "BOOBIES", GroupName: Name, SplitAfter: "Boobies", Words: Words,
            Created: names.Select(n => prefix + n).ToHashSet(StringComparer.Ordinal), CreatedBy: Plugin);
}
