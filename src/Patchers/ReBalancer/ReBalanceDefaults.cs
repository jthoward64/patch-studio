// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Balancer v1.0.pas

using PatchStudio.Contract;

namespace PatchStudio.Patchers.ReBalancer;

/// <summary>The script's own rules: a range by weapon or armor type, then a place in it by material.</summary>
internal static class ReBalanceDefaults
{
    public static IReadOnlyList<TableRow> Rules { get; } =
    [
        // default weapon base functions
        K("WeapTypeDagger", "4-11", true),
        K("WeapTypeSword", "7-14", true),
        K("WeapTypeWarAxe", "8-15", true),
        K("WeapTypeMace", "9-16", true),
        K("WeapTypeGreatsword", "15-24", true),
        K("WeapTypeBattleaxe", "16-25", true),
        K("WeapTypeWarhammer", "18-27", true),
        K("WeapTypeBow", "6-19", true),
        // default armor base functions
        K("ArmorGauntlets", "5-18", true),
        K("ArmorBoots", "5-20", true),
        K("ArmorHelmet", "10-23", true),
        K("ArmorShield", "15-36", true),
        K("ArmorCuirass", "20-50", false),
        // special weapon material functions
        E("SkyforgeSteel", "0.57", true),
        E("NordHero", "0.50", true),
        E("Silver", "0.2", true),
        E("Scimitar", "0.57", true),
        E("HuntingBow", "0.1", true),
        E("Forsworn", "0.43", true),
        E("DBBladeOfWoe", "1", true),
        // default weapon material functions
        K("WeapMaterialIron", "0", true),
        K("WeapMaterialImperial", "0.2", true),
        K("WeapMaterialSteel", "0.2", true),
        K("WeapMaterialDraugr", "0.19", true),
        K("WeapMaterialOrcish", "0.28", true),
        K("WeapMaterialDwarven", "0.43", true),
        K("WeapMaterialElven", "0.57", true),
        K("WeapMaterialDraugrHoned", "0.6", true),
        K("WeapMaterialGlass", "0.71", true),
        K("WeapMaterialEbony", "0.82", true),
        K("WeapMaterialDaedric", "1", false),
        // special armor material functions
        E("ArmorBlades", "0.6", true),
        E("ArmorGuard", "0.1", true),
        E("ArmorDraugr", "0.166", true),
        E("ArmorElvenLight", "0.2", true),
        E("ArmorStormcloakBear", "0.233", true),
        E("ArmorNightingale", "0.466", true),
        E("ArmorThievesGuildLeaderCuirassMercer", "1", true),
        E("ArmorThievesGuildLeader", "0.6", true),
        E("ArmorThievesGuild", "0.3", true),
        E("ArmorLinwe", "0.5", true),
        E("ArmorSummersetShadowsGuild", "0.3", true),
        // default armor material functions
        K("ArmorMaterialHide", "0", true),
        K("ArmorMaterialStormcloak", "0.033", true),
        K("VendorItemAnimalHide", "0.1", true),
        K("ArmorMaterialImperialLight", "0.1", true),
        K("ArmorMaterialImperialStudded", "0.1", true),
        K("ArmorMaterialStudded", "0.1", true),
        K("ArmorMaterialIron", "0.2", true),
        K("ArmorMaterialImperialHeavy", "0.166", true),
        K("ArmorMaterialLeather", "0.2", true),
        K("ArmorMaterialIronBanded", "0.266", true),
        K("ArmorMaterialElven", "0.3", true),
        K("ArmorMaterialSteel", "0.4", true),
        K("ArmorMaterialScaled", "0.4", true),
        K("ArmorMaterialDwarven", "0.466", true),
        K("ArmorMaterialElvenGilded", "0.5", true),
        K("ArmorMaterialGlass", "0.6", true),
        K("ArmorMaterialSteelPlate", "0.666", true),
        K("ArmorMaterialOrcish", "0.666", true),
        K("ArmorMaterialDragonscale", "0.7", true),
        K("ArmorMaterialEbony", "0.766", true),
        K("ArmorMaterialDragonplate", "0.866", true),
        K("ArmorMaterialDaedric", "0.966", false),
        // armor adjustment
        K("ArmorCuirass", "1", true),
        K("ArmorLight", "0.75", true),
    ];

    private static TableRow K(string keyword, string value, bool orElse) => Row(ReBalanceRules.HasKeyword, keyword, value, orElse);

    private static TableRow E(string text, string value, bool orElse) => Row(ReBalanceRules.EditorIdContains, text, value, orElse);

    private static TableRow Row(string condition, string text, string value, bool orElse) => new([condition, text, value, orElse ? "true" : "false"]);
}
