// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

internal static class SkyrimPacks
{
    private static readonly IReadOnlySet<string> Ocf = Plugins.Of("OCF.esp", "Update.esm");

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        // OCF and WACCF inject their keywords into Update.esm; OCF names each by the record type it is for
        new("Object Categorization Framework (OCF)", "OCF_HasEnchantment", ItemTypes.ArmorAndWeapon, Plugins: Ocf, Notes: new Dictionary<string, KeywordNote>
        {
            ["OCF_HasEnchantmentT"] = new("Enchanted", "Armor or a weapon that carries an enchantment; OCF gives it to every enchanted one"),
            ["OCF_HasEnchantmentF"] = new("Not enchanted", "Armor or a weapon without an enchantment; OCF gives it to every unenchanted one"),
        }),
        new("Object Categorization Framework (OCF)", "OCF_Weap", ItemTypes.Weapon, Plugins: Ocf),
        new("Object Categorization Framework (OCF)", "OCF_Ammo", new HashSet<string> { "Ammunition" }, Plugins: Ocf),
        new("Object Categorization Framework (OCF)", "OCF_Acti", new HashSet<string> { "Activator" }, Plugins: Ocf),
        new("Object Categorization Framework (OCF)", "OCF_Flor", new HashSet<string> { "Flora" }, Plugins: Ocf),
        new("Object Categorization Framework (OCF)", "OCF_Alch", new HashSet<string> { "Ingestible", "Ingredient" }, Plugins: Ocf),
        new("Object Categorization Framework (OCF)", "OCF_", ItemTypes.InventoryAndFlora, Plugins: Ocf),
        new("Weapons Armor Clothing & Clutter Fixes (WACCF)", "WAF_", ItemTypes.Inventory, Plugins: Plugins.Of("Update.esm")),
        new("SexLab", "SexLab", ItemTypes.Armor, Only: new HashSet<string> { "SexLabNoStrip" }),
        new("Heels", "", ItemTypes.Armor, Only: new HashSet<string> { "ClothingHH", "HighHeel", "checkHeels", "SLA_KillerHeels", "ArmorTypeHeels", "HeelsFixKeyword" }),
    ];
}
