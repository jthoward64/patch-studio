// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

internal static class SkyrimPacks
{
    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        // OCF and WACCF inject their keywords into Update.esm
        new("Object Categorization Framework", "OCF_", ItemTypes.InventoryAndFlora, Plugins: Plugins.Of("OCF.esp", "Update.esm")),
        new("WACCF", "WAF_", ItemTypes.Inventory, Plugins: Plugins.Of("Update.esm")),
        new("Devious Devices", "zad_Devious", ItemTypes.Armor,
            Plugins: Plugins.Of("Devious Devices - Assets.esm", "Devious Devices - Integration.esm", "Devious Devices - Expansion.esm")),
        new("SexLab", "SexLab", ItemTypes.Armor, Only: new HashSet<string> { "SexLabNoStrip" }),
        new("Heels", "", ItemTypes.Armor, Only: new HashSet<string> { "ClothingHH", "HighHeel", "checkHeels", "SLA_KillerHeels", "ArmorTypeHeels", "HeelsFixKeyword" }),
    ];
}
