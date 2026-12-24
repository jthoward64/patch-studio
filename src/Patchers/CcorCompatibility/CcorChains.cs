// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 kryptopyr
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Compatibility Script v2_4.pas

using static PatchStudio.Patchers.CcorCompatibility.CcorBranch;

namespace PatchStudio.Patchers.CcorCompatibility;

/// <summary>The script's if-else chains of styles and materials, in its order.</summary>
internal static class CcorChains
{
    private const string Style = "CCO_CategoryForgeStyle_";
    private const string Material = "CCO_CategoryForgeMaterial_";
    private const string Smelter = "CCO_CategorySmelter_";
    private const string TanRack = "CCO_CategoryTanRack_";

    public const string StyleOtherwise = Style + "Misc";
    public const string MaterialOtherwise = Material + "Misc";
    public const string SmelterOtherwise = Smelter + "Misc";
    public const string TanRackOtherwise = TanRack + "Misc";

    public static IReadOnlyList<CcorBranch> ForgeStyles { get; } =
    [
        B(Style + "Argonian", inName: ["Argonian", "Marsh", "Saxhleel", "An-Xileel"]),
        B(Style + "Khajiit", inName: ["Khajiit", "Elsweyr", "Senche"]),
        B(Style + "Akaviri", inName: ["Akavir", "Tsaesci", "Dragonguard", "Katana", "Tanto", "Ninjato", "Dadao", "Nodachi", "Wakizashi", "Changdao", "Daito", "Samurai"]),
        B(Style + "Redguard", ["WAF_WeapMaterialRedguard"], inName: ["Scimitar", "Hammerfell", "Redguard", "Yokuda", "Ra Gada", "Alik'r"]),
        B(Style + "Breton", inEditorId: ["Breton"], inName: ["Breton", "High Rock"]),
        B(Style + "SnowElf", inName: ["Snow Elf", "Snow Elv"]),
        B(Style + "Falmer",
            ["ArmorMaterialFalmer", "DLC1ArmorMaterialFalmerHardened", "DLC1ArmorMaterialFalmerHeavy", "DLC1ArmorMaterialFalmerHeavyOriginal", "WeapMaterialFalmer", "WeapMaterialFalmerHoned"],
            ["falmer"], ["falmer"]) with { Learning = "CCO_LearningFalmer" },
        B(Style + "Dwemer", inName: ["Dwarven", "Dwemer", "Aetherium"]),
        B(Style + "Bosmer", inEditorId: ["Bosmer"], inName: ["Bosmer", "Wood Elf", "Wood Elv", "Green Pact", "Wild Hunt", "Valenwood"]),
        B(Style + "Dunmer", ["ArmorMaterialEbony", "WeapMaterialEbony"], ["Dunmer"], ["Dunmer", "Dark Elf", "Dark Elv", "Morrowind", "Telvanni", "Redoran"]),
        B(Style + "FactionThalmor", ["WAF_ArmorMaterialThalmor"], inName: ["Justiciar", "Thalmor"]),
        B(Style + "Altmer", inEditorId: ["Aldmer", "Altmer", "Elven"], inName: ["Aldmer", "Altmer", "High Elf", "High Elv", "Summerset", "Elven", "Elvish"]),
        B(Style + "Orsimer", inName: ["Orcish", "Orsimer"]),
        B(Style + "NordAncient", inName: ["Ancient Nord"]) with { Learning = "CCO_LearningDraugr" },
        B(Style + "Nord", inName: ["Nordic", "Norse", "Skaal", "Viking"]),
        B(Style + "NordAncient", ["WAF_ArmorMaterialDraugr", "WeapMaterialDraugr", "WeapMaterialDraugrHoned"], ["Draugr"], ["Draugr"]) with { Learning = "CCO_LearningDraugr" },
        B(Style + "Nord", ["DLC2ArmorMaterialNordicHeavy", "DLC2ArmorMaterialNordicLight", "DLC2WeaponMaterialNordic", "DLC2WeapMaterialNordic", "WAF_MaterialNordic"], inName: ["Nord"]),
        B(Style + "Imperial",
            ["ArmorMaterialImperialHeavy", "ArmorMaterialImperialLight", "ArmorMaterialImperialStudded", "ArmorMaterialPenitus", "WeapMaterialImperial"], inName: ["Imperial", "Cyrodiil"]),
        B(Style + "FactionStormcloak", ["ArmorMaterialBearStormcloak", "ArmorMaterialStormcloak"], inName: ["Stormcloak"]),
        B(Style + "FactionNightingale", ["WAF_WeapNightingale"], inName: ["Nightingale"]),
        B(Style + "Daedra", ["ArmorMaterialDaedric", "WeapMaterialDaedric"], inName: ["Daedra", "Daedric", "Dremora"]),
        B(Style + "FactionThievesGuild",
            ["ArmorMaterialThievesGuild", "ArmorMaterialThievesGuildLeader", "WAF_ArmorMaterialTGLinwe", "WAF_ArmorMaterialTGSummerset", "WAF_WeapNightingale"],
            inName: ["Nightingale", "Thieves"]),
        B(Style + "FactionDarkBrotherhood", ["ArmorDarkBrotherhood", "WAF_ArmorDarkBrotherhoodAncient"], inName: ["Dark Brotherhood", "Shrouded", "Sithis", "Morag Tong"]),
        B(Style + "FactionDawnguard", ["DLC1ArmorMaterialDawnguard", "WAF_DLC1WeapMaterialDawnguard", "DLC1ArmorMaterialHunter"], inName: ["Dawnguard"]),
        B(Style + "Vampire", ["DLC1ArmorMaterialVampire"], ["Vampir", "Volkihar"], ["Vampir", "Volkihar"]),
        B(Style + "FactionBlades", ["ArmorMaterialBlades", "WAF_WeapMaterialBlades"], inName: ["Blades"]),
        B(Style + "FactionForsworn", ["ArmorMaterialForsworn", "WAF_WeapMaterialForsworn"], ["forsworn"], ["forsworn"]) with { Learning = "CCO_LearningForsworn" },
        B(Style + "FactionCompanions", ["WAF_ArmorWolf"], inName: ["Jorrvaskr", "Wolf", "Ysgramor"]),
        B(Style + "FactionMagesGuild", inName: ["College", "Mages Guild"]),
        B(Style + "FactionGuards", ["WAF_ArmorMaterialGuard"], inName: ["Guard", "Hold"]),
        B(Style + "FactionOther", ["WAF_MaterialFaction"]),
    ];

    public static IReadOnlyList<CcorBranch> ForgeMaterials { get; } =
    [
        B(Material + "Daedric", ["ArmorMaterialDaedric", "WeapMaterialDaedric"], inName: ["Daedra", "Daedric", "Dremora"]) with
        {
            Before = pass =>
            {
                if (pass.NotHas("CCO_OptionCraftDaedricOnlyAtNight"))
                {
                    pass.DaedricAtNight();
                }
            },
        },
        B(Material + "Ebony", ["ArmorMaterialEbony", "WeapMaterialEbony"], inName: ["Ebony"]),
        B(Material + "Dragon", ["ArmorMaterialDragonplate", "ArmorMaterialDragonscale", "DLC1WeapMaterialDragonbone"], inName: ["Alduin", "Dragon"]),
        B(Material + "Gold", inEditorId: ["Gold"], inName: ["Gold"]),
        B("CCO_MiscToolRecipes") with { Test = (item, _) => item.K("VendorItemClutter") && item.F("Glass") },
        B(Material + "Glass", ["ArmorMaterialGlass", "WeapMaterialGlass"], inName: ["Glass", "Malachite", "Moldavite"]),
        B(Material + "Stalhrim", ["DLC2ArmorMaterialStalhrimHeavy", "DLC2ArmorMaterialStalhrimLight", "DLC2WeaponMaterialStalhrim", "DLC2WeapMaterialStalhrim"], inName: ["Stalhrim"]),
        B(Material + "Quicksilver", inEditorId: ["Quicksilver", "Mithril"], inName: ["Quicksilver", "Mithril"]),
        B(Material + "Silver", ["WeapMaterialSilver", "WAF_MaterialSilver"], ["Silver"], ["Silver"]),
        B(Material + "Copper", inEditorId: ["Copper"], inName: ["Copper", "Brass", "Bronze"]),
        B(Material + "Calcinium", inEditorId: ["Calcinium"], inName: ["Calcinium"]),
        B(Material + "Galatite", inEditorId: ["Galatite"], inName: ["Galatite"]),
        B(Material + "Dwarven", ["ArmorMaterialDwarven", "DLC1LD_CraftingMaterialAetherium", "WeapMaterialDwarven"], inName: ["Dwarven Metal"]),
        B(Material + "Moonstone", ["ArmorMaterialElven", "ArmorMaterialElvenGilded", "WeapMaterialElven"], ["Moonstone"], ["Moonstone"]),
        B(Material + "Orichalcum", ["ArmorMaterialOrcish", "WeapMaterialOrcish"], ["Orichalcum", "Jade"], ["Orichalcum", "Jade"]),
        B(Material + "Chitin",
            ["DLC2ArmorMaterialChitinHeavy", "DLC2ArmorMaterialChitinLight", "DLC2ArmorMaterialMoragTong", "WAF_MaterialChitin", "ArmorMaterialFalmer", "WeapMaterialFalmer"],
            inName: ["Chitin"]),
        B(Material + "Bone", inName: ["Bone", "Tooth", "Tusk"]),
        B(Material + "Bonemold", ["DLC2ArmorMaterialBonemoldHeavy", "DLC2ArmorMaterialBonemoldLight", "WAF_MaterialBonemold"], inName: ["Bonemold"]),
        B(Material + "Wood", ["WeapMaterialWood"], inName: ["Wood"]),
        B(Material + "Stone", inName: ["Stone", "Flint"]),
        B(Material + "Iron", ["ArmorMaterialIron", "ArmorMaterialIronBanded", "WeapMaterialIron", "WAF_ArmorMaterialDraugr", "WeapMaterialDraugr"], inName: ["Iron"]),
        B(Material + "Steel", ["ArmorMaterialSteel", "ArmorMaterialSteelPlate", "WeapMaterialSteel"], inName: ["Steel"]),
        B(Material + "Leather", ["ArmorMaterialLeather"], inName: ["Leather"]),
        B(Material + "Hide", ["ArmorMaterialHide", "ArmorMaterialScaled", "ArmorMaterialStudded"], inName: ["Fur", "Hide", "Pelt"]),
        B(Material + "Arcane") with { Test = (item, pass) => item.K("WAF_MaterialArcane") || !pass.NotHas("ArcaneBlacksmith") },
        B(Material + "Cloth", ["ArmorClothing"], ["Robe"], ["Robe", "Cloth", "Linen"]),
    ];

    public static IReadOnlyList<CcorBranch> SmelterCategories { get; } =
    [
        B(Smelter + "Iron", inName: ["Iron"]),
        B(Smelter + "Steel", inName: ["Steel"]),
        B(Smelter + "Corundum", inName: ["Corundum", "Copper"]),
        B(Smelter + "Dwarven", inName: ["Dwarven", "Dwemer"]),
        B(Smelter + "Charcoal", inName: ["Charcoal", "Coal"]),
        B(Smelter + "Gold", inName: ["Gold"]),
        B(Smelter + "Quicksilver", inName: ["Quicksilver", "Mithril"]),
        B(Smelter + "Silver", inName: ["Silver"]),
        B(Smelter + "Moonstone", inName: ["Moonstone"]),
        B(Smelter + "Orichalcum", inName: ["Orichalcum"]),
        B(Smelter + "Misc", inEditorId: ["BYOHMaterialGlass"]),
        B(Smelter + "Glass", inName: ["Glass", "Malachite", "Moldavite"]),
        B(Smelter + "Ebony", inName: ["Ebony"]),
        B(Smelter + "Stalhrim", inName: ["Stalhrim"]),
        B(Smelter + "Calcinium", inName: ["Calcinium"]),
        B(Smelter + "Galatite", inName: ["Galatite"]),
        B(Smelter + "Organics", inName: ["Bone", "Leather", "Chitin", "Hide", "Fur", "Scale", "Wood"]),
    ];

    public static IReadOnlyList<CcorBranch> TanRackCategories { get; } =
    [
        B(TanRack + "Hide", ["ArmorMaterialHide", "ArmorMaterialScaled", "ArmorMaterialStudded"], inName: ["Fur", "Hide", "Pelt"]),
        B(TanRack + "Leather", ["ArmorMaterialLeather"], inName: ["Leather"]),
        B(TanRack + "Cloth", ["ArmorClothing", "WAF_ClothingCloak"], inName: ["Cloth", "Cloak", "Cape", "Linen"]),
    ];
}
