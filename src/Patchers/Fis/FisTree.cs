// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis;

/// <summary>The FIS picker's own tabs and groups, filled from FIS's taggroups whatever FallUI's settings.</summary>
internal static class FisTree
{
    public static readonly IReadOnlyList<FisTreeTab> Tabs =
    [
        new(Strings.TreeWeapons, "WEAPONS",
        [
            new(Strings.TreeMelee, ["melee_generic"],
            [
                new(Strings.TreeFist, "fist"),
                new(Strings.TreeBlunt, "blunt"),
                new(Strings.TreeBlade, "blade"),
                new(Strings.NodeOther, "melee"),
            ]),
            new(Strings.TreePistols, ["pistols"], [], FisTreeTags.Pistols),
            new(Strings.TreeShotguns, "shotguns"),
            new(Strings.TreeRifles, ["rifles"], [], FisTreeTags.Rifles),
            new(Strings.TreeHeavy, ["heavies"], [], FisTreeTags.Heavy),
            new(Strings.TreeEnergy, "energy", "grp_energy"),
            new(Strings.TreeExplosives, [],
            [
                new(Strings.TreeGrenades, ["grenades"], [], FisTreeTags.Grenades),
                new(Strings.TreeMines, ["mines"], [], FisTreeTags.Mines),
            ]),
            new(Strings.TreeUniques, "uniques"),
        ]),
        new(Strings.TreeApparel, "APPAREL",
        [
            new(Strings.TreeArmor, "armors"),
            new(Strings.TreePowerArmor, ["powerarmors"], [], FisTreeTags.PowerArmor),
            new(Strings.TreeClothing, ["clothes"], [], FisTreeTags.Clothing),
            new(Strings.TreeHeadwear, "headwear", "app_headwears"),
            new(Strings.TreeAccessories, "accessories"),
            new(Strings.TreeUnderarmor, "underarmor"),
            new(Strings.TreeClothingPieces, [],
            [
                new(Strings.TreeArms, "app_arms"),
                new(Strings.TreeTorso, "app_torsos"),
                new(Strings.TreeLegs, "app_legs"),
                new(Strings.NodeOther, "app_other", "app_bodywears"),
            ]),
            new(Strings.TreeGearSets, "gearsets", "synth"),
            new(Strings.TreeNonHuman, [],
            [
                new(Strings.TreeDog, "dogs"),
                new(Strings.TreeSuperMutant, "supermutants", "supermutant"),
            ]),
            new(Strings.TreeClothingPacks, [], [], FisTreeTags.ClothingPacks, Addons: true),
        ]),
        new(Strings.TreeAid, "AID",
        [
            new(Strings.TreeMedicine, "meds"),
            new(Strings.TreeConditions, [], [], FisTreeTags.Conditions),
            new(Strings.TreeChems, "drugs"),
            new(Strings.TreeFood, "foods"),
            new(Strings.TreeRawIngredients, ["raws"], [], FisTreeTags.RawIngredients),
            new(Strings.TreeDrinks, "drinks"),
            new(Strings.TreeAlcohol, "alcs"),
            new(Strings.TreeDarts, "syringes", "syringer_ammo"),
            new(Strings.TreeCollectibles, "AidCollectibe"),
        ]),
        new(Strings.TreeMisc, "MISC",
        [
            new(Strings.TreeValuables, ["valuables"], [], FisTreeTags.Valuables),
            new(Strings.TreeToys, "MiscToy"),
            new(Strings.TreeBoardgames, "BoardCard"),
            new(Strings.TreeModels, ["ModelCollect", "KetCollect"], [], FisTreeTags.Models),
            new(Strings.TreeBobbleheads, "bobbleheads"),
            new(Strings.TreeMagazines, "mags", "aidmags"),
            new(Strings.TreeNotes, "notes"),
            new(Strings.TreeHolotapes, "holos"),
            new(Strings.TreeHolotapeGames, "games"),
            new(Strings.TreeKeys, "keys", "bobbypins"),
            new(Strings.TreeDevices, ["devices"], [], FisTreeTags.Devices),
            new(Strings.TreeSettings, ["settings", "AidSettings"], [], FisTreeTags.Settings),
            new(Strings.TreeQuestItems, "Quest"),
            new(Strings.TreeCamping, ["CampingEQ"], [], FisTreeTags.Camping),
            new(Strings.TreeTrash, "trash"),
            new(Strings.NodeOther, "misc_other"),
        ]),
        new(Strings.TreeJunk, "JUNK",
        [
            new(Strings.TreeResources, "resources"),
            new(Strings.TreeScrap, ["junk_scraps"], [], FisTreeTags.Scrap),
            new(Strings.TreeBottles, "junk_bottles"),
            new(Strings.TreeCurrencies, "junk_currency"),
            new(Strings.TreeAmmoParts, [], [], FisTreeTags.AmmoParts),
        ]),
        new(Strings.TreeAmmo, "AMMO",
        [
            new(Strings.TreeRounds, "ammo_caliber"),
            new(Strings.TreeShells, "ammo_shells"),
            new(Strings.TreeEnergy, ["ammo_energy"], [], FisTreeTags.AmmoEnergy),
            new(Strings.TreeMissiles, "ammo_missiles"),
            new(Strings.TreeCannon, "ammo_cannon"),
            new(Strings.TreeFusionCores, "fusioncores"),
            new(Strings.NodeOther, ["ammo_other", "ammo"], [], FisTreeTags.AmmoOther),
        ]),
        new(Strings.TreeMods, "MODS",
        [
            new(Strings.TreeWeaponParts, [], [], FisTreeTags.WeaponParts),
            new(Strings.TreeMeleeMods, [], [], FisTreeTags.MeleeMods),
            new(Strings.TreeArmorMods, [], [], FisTreeTags.ArmorMods),
            new(Strings.TreePowerArmorMods, [], [], FisTreeTags.PowerArmorMods),
            new(Strings.TreeRobotParts, [], [], FisTreeTags.RobotParts),
            new(Strings.TreeGeneral, [], [], FisTreeTags.GeneralMods),
            new(Strings.TreeStickers, "stickermods"),
            new(Strings.TreePlates, "plates"),
        ]),
        new(Strings.NodeOther, null,
        [
            new(Strings.TreeQuests, [], [], FisTreeTags.Quests),
            new(Strings.TreeLocations, [], [], FisTreeTags.Locations),
            new(Strings.TreeRadio, [], [], FisTreeTags.Radio),
            new(Strings.TreeSymbols, [], [], FisTreeTags.Symbols),
            new(Strings.TreeSimSettlements, [], [], FisTreeTags.SimSettlements),
            new(Strings.TreeFlags, [], [], FisTreeTags.Flags),
            new(Strings.TreeStoryWealth, [], [], FisTreeTags.StoryWealth),
        ]),
    ];

    /// <summary>FIS taggroups that only hold others, which the tree spreads over its own groups.</summary>
    public static readonly IReadOnlySet<string> Containers = new HashSet<string>(StringComparer.Ordinal)
    {
        "explosives", "guns", "all", "scraps", "grp_hum_clt", "grp_non_hum",
    };

    /// <summary>The FIS taggroups the tree names, those it spreads included.</summary>
    public static readonly IReadOnlySet<string> Known =
        Tabs.SelectMany(t => t.Nodes).SelectMany(n => n.All).SelectMany(n => n.Groups).Concat(Containers).ToHashSet(StringComparer.Ordinal);
}
