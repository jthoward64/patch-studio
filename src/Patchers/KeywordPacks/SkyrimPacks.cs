// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

internal static class SkyrimPacks
{
    public const string OcfName = "Object Categorization Framework";
    public const string SexLab = "SexLab";

    public const string WaccfName = "Weapons Armor Clothing & Clutter Fixes";

    private static readonly IReadOnlySet<string> Ocf = Plugins.Of("OCF.esp", "Update.esm");

    // OCF's abbreviated parts, by the word after OCF_
    private static readonly IReadOnlyDictionary<string, string> OcfWords = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Acti"] = Strings.WordActivator,
        ["Alch"] = Strings.WordIngestible,
        ["Flor"] = Strings.WordFlora,
        ["Has"] = Strings.WordEnchantment,
        ["Mat"] = Strings.WordMaterial,
        ["Weap"] = Strings.WordWeapon,
        ["var"] = Strings.WordExclusions,
    };

    // WACCF's parts named by a word that does not say what they are
    private static readonly IReadOnlyDictionary<string, string> WaccfWords = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Perk"] = Strings.WordPerk,
        ["Protective"] = Strings.WordProtective,
        ["Temper"] = Strings.WordTemper,
        ["Treat"] = Strings.WordTreat,
        ["Weap"] = Strings.WordWeapon,
    };

    private static KeywordFamily Waccf(IReadOnlySet<string>? only = null, string? exclusiveGroup = null) =>
        new(WaccfName, "WAF_", ItemTypes.Inventory, exclusiveGroup, only, Plugins.Of("Update.esm"), Group: "WACCF", GroupName: WaccfName, SplitAfter: "WAF_", Words: WaccfWords);

    // editor IDs ending in two-digit levels
    private static HashSet<string> Levels(string prefix, int first, int last) => [.. Enumerable.Range(first, last - first + 1).Select(n => $"{prefix}{n:00}")];

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        // OCF and WACCF inject their keywords into Update.esm; OCF names each by the record type it is for
        new(OcfName, "OCF_HasEnchantment", ItemTypes.ArmorAndWeapon, Plugins: Ocf, Group: "OCF", GroupName: OcfName, SplitAfter: "OCF_", Words: OcfWords, Notes: new Dictionary<string, KeywordNote>
        {
            ["OCF_HasEnchantmentT"] = new(Strings.NoteEnchanted, Strings.NoteEnchantedDescription),
            ["OCF_HasEnchantmentF"] = new(Strings.NoteNotEnchanted, Strings.NoteNotEnchantedDescription),
        }),
        new(OcfName, "OCF_Weap", ItemTypes.Weapon, Plugins: Ocf, Group: "OCF", GroupName: OcfName, SplitAfter: "OCF_", Words: OcfWords),
        new(OcfName, "OCF_Ammo", new HashSet<string> { "Ammunition" }, Plugins: Ocf, Group: "OCF", GroupName: OcfName, SplitAfter: "OCF_", Words: OcfWords),
        new(OcfName, "OCF_Acti", new HashSet<string> { "Activator" }, Plugins: Ocf, Group: "OCF", GroupName: OcfName, SplitAfter: "OCF_", Words: OcfWords),
        new(OcfName, "OCF_Flor", new HashSet<string> { "Flora" }, Plugins: Ocf, Group: "OCF", GroupName: OcfName, SplitAfter: "OCF_", Words: OcfWords),
        new(OcfName, "OCF_Alch", new HashSet<string> { "Ingestible", "Ingredient" }, Plugins: Ocf, Group: "OCF", GroupName: OcfName, SplitAfter: "OCF_", Words: OcfWords),
        new(OcfName, "OCF_", ItemTypes.InventoryAndFlora, Plugins: Ocf, Group: "OCF", GroupName: OcfName, SplitAfter: "OCF_", Words: OcfWords),
        // WACCF's levels a record holds one of: fist damage and a clothing's armor rating
        Waccf(Levels("WAF_PerkFists", 5, 12), "WACCF/PerkFists"),
        Waccf(Levels("WAF_ProtectiveClothingCCF_", 1, 30), "WACCF/ProtectiveClothing"),
        Waccf(),
        new(SexLab, "SexLab", ItemTypes.Armor, Only: new HashSet<string> { "SexLabNoStrip" }, Group: "SexLab"),
        new(Strings.CategoryHeels, "", ItemTypes.Armor, Only: new HashSet<string> { "ClothingHH", "HighHeel", "checkHeels", "SLA_KillerHeels", "ArmorTypeHeels", "HeelsFixKeyword" }, Group: "Heels"),
        .. Boobies.All,
        .. HelmetToggle.All,
        .. WeaponTypes.All,
        .. EatingAnimations.All,
        .. Interactions.All,
    ];
}
