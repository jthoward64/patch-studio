// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

internal static class SkyrimPacks
{
    private static readonly IReadOnlySet<string> Ocf = Plugins.Of("OCF.esp", "Update.esm");

    // OCF's abbreviated parts, by the word after OCF_
    private static readonly IReadOnlyDictionary<string, string> OcfWords = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Acti"] = "Activator",
        ["Alch"] = "Ingestible",
        ["Flor"] = "Flora",
        ["Has"] = "Enchantment",
        ["Mat"] = "Material",
        ["Weap"] = "Weapon",
        ["var"] = "Exclusions",
    };

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        // OCF and WACCF inject their keywords into Update.esm; OCF names each by the record type it is for
        new("Object Categorization Framework (OCF)", "OCF_HasEnchantment", ItemTypes.ArmorAndWeapon, Plugins: Ocf, Group: "OCF", SplitAfter: "OCF_", Words: OcfWords, Notes: new Dictionary<string, KeywordNote>
        {
            ["OCF_HasEnchantmentT"] = new("Enchanted", "Armor or a weapon that carries an enchantment; OCF gives it to every enchanted one"),
            ["OCF_HasEnchantmentF"] = new("Not enchanted", "Armor or a weapon without an enchantment; OCF gives it to every unenchanted one"),
        }),
        new("Object Categorization Framework (OCF)", "OCF_Weap", ItemTypes.Weapon, Plugins: Ocf, Group: "OCF", SplitAfter: "OCF_", Words: OcfWords),
        new("Object Categorization Framework (OCF)", "OCF_Ammo", new HashSet<string> { "Ammunition" }, Plugins: Ocf, Group: "OCF", SplitAfter: "OCF_", Words: OcfWords),
        new("Object Categorization Framework (OCF)", "OCF_Acti", new HashSet<string> { "Activator" }, Plugins: Ocf, Group: "OCF", SplitAfter: "OCF_", Words: OcfWords),
        new("Object Categorization Framework (OCF)", "OCF_Flor", new HashSet<string> { "Flora" }, Plugins: Ocf, Group: "OCF", SplitAfter: "OCF_", Words: OcfWords),
        new("Object Categorization Framework (OCF)", "OCF_Alch", new HashSet<string> { "Ingestible", "Ingredient" }, Plugins: Ocf, Group: "OCF", SplitAfter: "OCF_", Words: OcfWords),
        new("Object Categorization Framework (OCF)", "OCF_", ItemTypes.InventoryAndFlora, Plugins: Ocf, Group: "OCF", SplitAfter: "OCF_", Words: OcfWords),
        new("Weapons Armor Clothing & Clutter Fixes (WACCF)", "WAF_", ItemTypes.Inventory, Plugins: Plugins.Of("Update.esm"), Group: "WACCF", SplitAfter: "WAF_"),
        new("SexLab", "SexLab", ItemTypes.Armor, Only: new HashSet<string> { "SexLabNoStrip" }, Group: "SexLab"),
        new("Heels", "", ItemTypes.Armor, Only: new HashSet<string> { "ClothingHH", "HighHeel", "checkHeels", "SLA_KillerHeels", "ArmorTypeHeels", "HeelsFixKeyword" }, Group: "Heels"),
    ];
}
