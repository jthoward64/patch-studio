// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.SkyUI;

internal static class Materials
{
    // processMaterialKeywords: the first entry with any of its keywords wins
    private static readonly (string Display, string[] Keywords)[] Order =
    [
        ("Daedric", ["ArmorMaterialDaedric", "WeapMaterialDaedric"]),
        ("Dragonplate", ["ArmorMaterialDragonplate"]),
        ("Dragonscale", ["ArmorMaterialDragonscale"]),
        ("Dwarven", ["ArmorMaterialDwarven", "WeapMaterialDwarven"]),
        ("Ebony", ["ArmorMaterialEbony", "WeapMaterialEbony"]),
        ("Elven", ["ArmorMaterialElven", "WeapMaterialElven"]),
        ("Elven Gilded", ["ArmorMaterialElvenGilded"]),
        ("Glass", ["ArmorMaterialGlass", "WeapMaterialGlass"]),
        ("Hide", ["ArmorMaterialHide"]),
        ("Imperial", ["ArmorMaterialImperialHeavy", "ArmorMaterialImperialLight", "WeapMaterialImperial"]),
        ("Studded", ["ArmorMaterialImperialStudded"]),
        ("Iron", ["ArmorMaterialIron", "WeapMaterialIron"]),
        ("Iron Banded", ["ArmorMaterialIronBanded"]),
        ("Vampire", ["DLC1ArmorMaterialVampire"]),
        ("Leather", ["ArmorMaterialLeather"]),
        ("Orcish", ["ArmorMaterialOrcish", "WeapMaterialOrcish"]),
        ("Scaled", ["ArmorMaterialScaled"]),
        ("Steel", ["ArmorMaterialSteel", "WeapMaterialSteel"]),
        ("Steel Plate", ["ArmorMaterialSteelPlate"]),
        ("Stormcloak", ["ArmorMaterialStormcloak"]),
        ("Studded", ["ArmorMaterialStudded"]),
        ("Dawnguard", ["DLC1ArmorMaterialDawnguard"]),
        ("Falmer Hardened", ["DLC1ArmorMaterialFalmerHardened", "DLC1ArmorMaterialFalmerHeavy"]),
        ("Hunter", ["DLC1ArmorMaterialHunter"]),
        ("Aetherium", ["DLC1LD_CraftingMaterialAetherium"]),
        ("Dragonbone", ["DLC1WeapMaterialDragonbone"]),
        ("Bonemold", ["DLC2ArmorMaterialBonemoldHeavy", "DLC2ArmorMaterialBonemoldLight"]),
        ("Chitin", ["DLC2ArmorMaterialChitinHeavy", "DLC2ArmorMaterialChitinLight"]),
        ("Morag Tong", ["DLC2ArmorMaterialMoragTong"]),
        ("Nordic", ["DLC2ArmorMaterialNordicHeavy", "DLC2ArmorMaterialNordicLight", "DLC2WeaponMaterialNordic"]),
        ("Stalhrim", ["DLC2ArmorMaterialStalhrimHeavy", "DLC2ArmorMaterialStalhrimLight", "DLC2WeaponMaterialStalhrim"]),
        ("Deathbrand", ["DLC2dunHaknirArmor"]),
        ("Draugr", ["WeapMaterialDraugr"]),
        ("Draugr Honed", ["WeapMaterialDraugrHoned"]),
        ("Falmer", ["WeapMaterialFalmer"]),
        ("Falmer Honed", ["WeapMaterialFalmerHoned"]),
        ("Silver", ["WeapMaterialSilver"]),
        ("Wood", ["WeapMaterialWood"]),
    ];

    public static PreviewRow Of(IReadOnlySet<string> keywords)
    {
        foreach (var (display, names) in Order)
        {
            if (names.FirstOrDefault(keywords.Contains) is { } keyword)
            {
                return new PreviewRow("Material", display, keyword);
            }
        }
        return new PreviewRow("Material", "Other", "No material keyword SkyUI reads");
    }
}
