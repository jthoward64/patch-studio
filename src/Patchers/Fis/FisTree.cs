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
                new(Strings.TreeFist, "fist") { Also = FisTreeTags.AlsoFist },
                new(Strings.TreeBlunt, "blunt"),
                new(Strings.TreeBlade, "blade") { Also = FisTreeTags.AlsoBlade },
                new(Strings.NodeOther, "melee"),
            ]),
            new(Strings.TreePistols, ["pistols"], [], FisTreeTags.Pistols) { Also = FisTreeTags.AlsoPistols },
            new(Strings.TreeShotguns, "shotguns") { Also = FisTreeTags.AlsoShotguns },
            new(Strings.TreeRifles, ["rifles"], [], FisTreeTags.Rifles) { Also = FisTreeTags.AlsoRifles },
            new(Strings.TreeHeavy, ["heavies"], [], FisTreeTags.Heavy) { Also = FisTreeTags.AlsoHeavy },
            new(Strings.TreeEnergy, "energy", "grp_energy") { Also = FisTreeTags.AlsoEnergy },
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
            new(Strings.TreeHeadwear, "headwear", "app_headwears") { Also = FisTreeTags.AlsoHeadwear },
            new(Strings.TreeAccessories, "accessories") { Also = FisTreeTags.AlsoAccessories },
            new(Strings.TreeUnderarmor, "underarmor") { Also = FisTreeTags.AlsoUnderarmor },
            new(Strings.TreeClothingPieces, [],
            [
                new(Strings.TreeArms, "app_arms"),
                new(Strings.TreeTorso, "app_torsos"),
                new(Strings.TreeLegs, "app_legs"),
                new(Strings.NodeOther, "app_other", "app_bodywears"),
            ]),
            new(Strings.TreeGearSets, "gearsets", "synth") { Also = FisTreeTags.AlsoGearSets },
            new(Strings.TreeNonHuman, [],
            [
                new(Strings.TreeDog, "dogs"),
                new(Strings.TreeSuperMutant, "supermutants", "supermutant"),
            ]),
            new(Strings.TreeClothingPacks, [], [], FisTreeTags.ClothingPacks, Addons: true),
        ]),
        new(Strings.TreeAid, "AID",
        [
            new(Strings.TreeMedicine, "meds") { Also = FisTreeTags.AlsoMedicine },
            new(Strings.TreeConditions, [], [], FisTreeTags.Conditions),
            new(Strings.TreeChems, "drugs") { Also = FisTreeTags.AlsoChems },
            new(Strings.TreeFood, "foods") { Also = FisTreeTags.AlsoRawFood },
            new(Strings.TreeRawIngredients, ["raws"], [], FisTreeTags.RawIngredients) { Also = FisTreeTags.AlsoRawFood },
            new(Strings.TreeDrinks, "drinks") { Also = FisTreeTags.AlsoDrinks },
            new(Strings.TreeAlcohol, "alcs"),
            new(Strings.TreeDarts, "syringes", "syringer_ammo"),
            new(Strings.TreeCollectibles, "AidCollectibe"),
        ]),
        new(Strings.TreeMisc, "MISC",
        [
            new(Strings.TreeValuables, ["valuables"], [], FisTreeTags.Valuables) { Also = FisTreeTags.AlsoValuables },
            new(Strings.TreeToys, "MiscToy") { Also = FisTreeTags.AlsoToys },
            new(Strings.TreeBoardgames, "BoardCard") { Also = FisTreeTags.AlsoBoardgames },
            new(Strings.TreeModels, ["ModelCollect", "KetCollect"], [], FisTreeTags.Models),
            new(Strings.TreeBobbleheads, "bobbleheads"),
            new(Strings.TreeMagazines, "mags", "aidmags"),
            new(Strings.TreeNotes, "notes"),
            new(Strings.TreeHolotapes, "holos"),
            new(Strings.TreeHolotapeGames, "games"),
            new(Strings.TreeKeys, "keys", "bobbypins"),
            new(Strings.TreeDevices, ["devices"], [], FisTreeTags.Devices) { Also = FisTreeTags.AlsoDevices },
            new(Strings.TreeSettings, ["settings", "AidSettings"], [], FisTreeTags.Settings),
            new(Strings.TreeQuestItems, "Quest") { Also = FisTreeTags.AlsoQuestItems },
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
            new(Strings.TreeEnergy, ["ammo_energy"], [], FisTreeTags.AmmoEnergy) { Also = FisTreeTags.AlsoAmmoEnergy },
            new(Strings.TreeMissiles, "ammo_missiles"),
            new(Strings.TreeCannon, "ammo_cannon"),
            new(Strings.TreeFusionCores, "fusioncores"),
            new(Strings.NodeOther, ["ammo_other", "ammo"], [], FisTreeTags.AmmoOther) { Also = FisTreeTags.AlsoAmmoOther },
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
            new(Strings.TreeQuests, [], [], FisTreeTags.Quests) { Also = FisTreeTags.Quests },
            new(Strings.TreeLocations, [], [], FisTreeTags.Locations) { Also = FisTreeTags.AlsoLocations },
            new(Strings.TreeRadio, [], [], FisTreeTags.Radio) { Also = FisTreeTags.AlsoRadio },
            new(Strings.TreeSymbols, [], [], FisTreeTags.Symbols) { Also = FisTreeTags.Symbols },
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
