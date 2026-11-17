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
        new("Object Categorization Framework", "OCF_Weap", ItemTypes.Weapon, Plugins: Ocf),
        new("Object Categorization Framework", "OCF_Ammo", new HashSet<string> { "Ammunition" }, Plugins: Ocf),
        new("Object Categorization Framework", "OCF_Acti", new HashSet<string> { "Activator" }, Plugins: Ocf),
        new("Object Categorization Framework", "OCF_Flor", new HashSet<string> { "Flora" }, Plugins: Ocf),
        new("Object Categorization Framework", "OCF_Alch", new HashSet<string> { "Ingestible", "Ingredient" }, Plugins: Ocf),
        new("Object Categorization Framework", "OCF_", ItemTypes.InventoryAndFlora, Plugins: Ocf),
        new("WACCF", "WAF_", ItemTypes.Inventory, Plugins: Plugins.Of("Update.esm")),
        new("Devious Devices", "zad_Devious", ItemTypes.Armor,
            Plugins: Plugins.Of("Devious Devices - Assets.esm", "Devious Devices - Integration.esm", "Devious Devices - Expansion.esm")),
        new("SexLab", "SexLab", ItemTypes.Armor, Only: new HashSet<string> { "SexLabNoStrip" }),
        new("Heels", "", ItemTypes.Armor, Only: new HashSet<string> { "ClothingHH", "HighHeel", "checkHeels", "SLA_KillerHeels", "ArmorTypeHeels", "HeelsFixKeyword" }),
    ];
}
