// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using PatchStudio.Patchers.Kit;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Vanilla;

public sealed class VanillaPatcherTests
{
    [Fact]
    public void OffersTheMastersKeywordFamiliesAsTraits()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "ArmorHeavy", "ArmorLight", "ArmorMaterialIronBanded", "ArmorMaterialMS02Forsworn", "WeapTypeBattleaxe", "VendorItemArmor", "MagicDisallowEnchanting", "LocTypeCity" })
        {
            master.Keywords.AddNew(id);
        }
        var other = new Skyrim.SkyrimMod(ModKey.FromFileName("Mod.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        other.Keywords.AddNew("ArmorMaterialMod");

        var session = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.SkyrimSE, master, other));

        session.Traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category)).ShouldBe(
        [
            ("ArmorHeavy", "Heavy", "Weight class"),
            ("ArmorLight", "Light", "Weight class"),
            ("ArmorMaterialIronBanded", "Iron Banded", "Armor material"),
            ("ArmorMaterialMS02Forsworn", "MS02 Forsworn", "Armor material"),
            ("WeapTypeBattleaxe", "Battleaxe", "Weapon type"),
            ("VendorItemArmor", "Armor", "Vendor"),
            ("MagicDisallowEnchanting", "Magic Disallow Enchanting", "Other"),
            ("LocTypeCity", "City", "Location type"),
        ]);
    }

    [Fact]
    public void OffersEachMastersWeaponMaterialsInOneExclusiveGroup()
    {
        var skyrim = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        skyrim.Keywords.AddNew("WeapMaterialIron");
        var dawnguard = new Skyrim.SkyrimMod(ModKey.FromFileName("Dawnguard.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        dawnguard.Keywords.AddNew("DLC1WeapMaterialDragonbone");
        var dragonborn = new Skyrim.SkyrimMod(ModKey.FromFileName("Dragonborn.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        dragonborn.Keywords.AddNew("DLC2WeaponMaterialNordic");
        dragonborn.Keywords.AddNew("DLC2WeaponMaterialStalhrim");

        var session = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.SkyrimSE, skyrim, dawnguard, dragonborn));

        session.Traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category, t.Info.ExclusiveGroup)).ShouldBe(
        [
            ("WeapMaterialIron", "Iron", "Weapon material", "WeaponMaterial"),
            ("DLC1WeapMaterialDragonbone", "Dragonbone", "Weapon material", "WeaponMaterial"),
            ("DLC2WeaponMaterialNordic", "Nordic", "Weapon material", "WeaponMaterial"),
            ("DLC2WeaponMaterialStalhrim", "Stalhrim", "Weapon material", "WeaponMaterial"),
        ], ignoreOrder: true);
    }

    [Fact]
    public void OffersTheKeywordsOfTheGamesOwnCreationClubPluginsButNotOfMods()
    {
        var skyrim = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        skyrim.Keywords.AddNew("WeapMaterialIron");
        var saints = new Skyrim.SkyrimMod(ModKey.FromFileName("ccBGSSSE025-AdvDSGS.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        saints.Keywords.AddNew("ccBGSSSE025_WeapMaterialAmber");
        var mod = new Skyrim.SkyrimMod(ModKey.FromFileName("ccLookalike.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        mod.Keywords.AddNew("WeapMaterialMod");
        var modlist = new TestModlist(GameRelease.SkyrimSE, skyrim, saints, mod) { GamePlugins = new HashSet<ModKey> { skyrim.ModKey, saints.ModKey } };

        var names = BuiltPatchers.Open("vanilla", modlist).Traits.Select(t => t.Info.Name).ToList();
        var withoutHost = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.SkyrimSE, skyrim, saints, mod)).Traits.Select(t => t.Info.Name).ToList();

        var amber = BuiltPatchers.Open("vanilla", modlist).Traits.Single(t => t.Info.Name == "ccBGSSSE025_WeapMaterialAmber").Info;
        (amber.DisplayName, amber.Category, amber.ExclusiveGroup).ShouldBe(("Amber", "Weapon material", "WeaponMaterial"));
        names.ShouldBe(["WeapMaterialIron", "ccBGSSSE025_WeapMaterialAmber"], ignoreOrder: true);
        withoutHost.ShouldBe(["WeapMaterialIron"]);
    }

    [Fact]
    public void KnowsWhichRecordTypesUseAKeywordGoingByItsOwnPluginWhenItUsesItAndEveryPluginWhenNot()
    {
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        var gun = master.Keywords.AddNew("ma_Gun");
        var both = master.Keywords.AddNew("ma_Both");
        var borrowed = master.Keywords.AddNew("ma_Borrowed");
        master.Keywords.AddNew("ma_Unused");
        var torso = master.Keywords.AddNew("ArmorBodyPartChest");
        master.Weapons.AddNew("Pistol").Keywords = [gun.ToLink(), both.ToLink()];
        master.Armors.AddNew("Vest").Keywords = [both.ToLink(), torso.ToLink()];
        var mod = new Fallout4.Fallout4Mod(ModKey.FromFileName("Suit.esp"), Fallout4.Fallout4Release.Fallout4);
        var suit = mod.Armors.AddNew("Suit");
        suit.Keywords = [gun.ToLink(), borrowed.ToLink()];
        mod.Weapons.AddNew("Rifle").Keywords = [borrowed.ToLink()];
        ModAssociations(master);
        var modlist = new TestModlist(GameRelease.Fallout4, master, mod);

        var traits = BuiltPatchers.Open("vanilla", modlist).Traits.ToDictionary(t => t.Info.Name);

        traits["ma_Gun"].UsedOn.ShouldBe(["Weapon"]);
        traits["ma_Both"].UsedOn.ShouldBe(["Armor", "Weapon"], ignoreOrder: true);
        traits["ma_Borrowed"].UsedOn.ShouldBe(["Armor", "Weapon"], ignoreOrder: true);
        traits["ma_Unused"].UsedOn.ShouldNotBeNull().ShouldBeEmpty();
        traits["ArmorBodyPartChest"].UsedOn.ShouldBeNull();
        traits["ma_Gun"].AppliesTo(modlist.Context(suit)).ShouldBeTrue();
        traits["ma_Unused"].AppliesTo(modlist.Context(master.Weapons.Single())).ShouldBeTrue();
    }

    [Fact]
    public void LaysOutTypesAsWarningSelectsLongFamiliesAsListsAndInstanceNamingAsAdvanced()
    {
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        foreach (var id in new[] { "ObjectTypeArmor", "ObjectTypeWeapon", "ArmorTypePower", "ArmorTypeHat", "dn_PowerArmor" })
        {
            master.Keywords.AddNew(id);
        }
        for (var i = 1; i <= Patchers.Kit.KeywordLayout.ListAbove + 1; i++)
        {
            master.Keywords.AddNew($"ma_Mod{i}");
        }
        ModAssociations(master);

        var root = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.Fallout4, master)).Layout.ShouldBeOfType<TraitSection>();

        var type = Sole(root.Children[0], "Object type").ShouldBeOfType<TraitSelect>();
        (type.WarnOnReplace, type.Traits.Count).ShouldBe((true, 2));
        var armorType = Sole(root.Children[1], "Armor type").ShouldBeOfType<TraitSelect>();
        (armorType.WarnOnReplace, armorType.Traits.Count).ShouldBe((true, 2));
        var mods = Sole(root.Children[2], "Mod association").ShouldBeOfType<TraitList>();
        (mods.WarnOnReplace, mods.Traits.Count).ShouldBe((false, Patchers.Kit.KeywordLayout.ListAbove + 1));
        var advanced = root.Children[^1].ShouldBeOfType<TraitSection>();
        (advanced.Name, advanced.Collapsed).ShouldBe(("Advanced", true));
        Sole(advanced.Children.ShouldHaveSingleItem(), "Instance naming").ShouldBeOfType<TraitCheckboxes>();
    }

    [Fact]
    public void PutsACategorysExclusiveKeywordsInASelectAndTheRestBesideIt()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "VendorItemArmor", "VendorItemClothing", "VendorNoSale" })
        {
            master.Keywords.AddNew(id);
        }

        var root = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.SkyrimSE, master)).Layout.ShouldBeOfType<TraitSection>();

        var select = Sole(root.Children.ShouldHaveSingleItem(), "Vendor").ShouldBeOfType<TraitSelect>();
        select.Name.ShouldBeNull();
        select.Traits.ShouldBe(["VendorItemArmor", "VendorItemClothing"]);
        select.Toggles.ShouldBe(["VendorNoSale"]);
    }

    [Fact]
    public void ApplyingAKeywordReplacesTheOthersOfItsGroup()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var heavy = master.Keywords.AddNew("ArmorHeavy");
        var light = master.Keywords.AddNew("ArmorLight");
        var vendor = master.Keywords.AddNew("VendorItemArmor");
        var armor = master.Armors.AddNew("Cuirass");
        armor.Keywords = [light.ToLink(), vendor.ToLink()];
        var sword = master.Weapons.AddNew("Sword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var trait = BuiltPatchers.Open("vanilla", modlist).Traits.Single(t => t.Info.Name == "ArmorHeavy");

        trait.Info.ExclusiveGroup.ShouldBe("WeightClass");
        trait.IsPresent(modlist.Context(armor)).ShouldBeFalse();
        BuiltPatchers.Open("vanilla", modlist).Traits.Single(t => t.Info.Name == "ArmorLight").IsPresent(modlist.Context(armor)).ShouldBeTrue();
        trait.AppliesTo(modlist.Context(sword)).ShouldBeFalse();
        trait.Expand(modlist.Context(armor)).ShouldBe(
        [
            new Edit(armor.FormKey, new RemoveKeyword(new KeywordForm(light.FormKey))),
            new Edit(armor.FormKey, new AddKeyword(new KeywordForm(heavy.FormKey))),
        ]);
    }

    [Fact]
    public void OffersHatHelmetAndPowerAsOneArmorTypeAndLeavesTheOtherArmorTypeKeywordsAlone()
    {
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        var hat = master.Keywords.AddNew("ArmorTypeHat");
        var helmet = master.Keywords.AddNew("ArmorTypeHelmet");
        master.Keywords.AddNew("ArmorTypePower");
        var light = master.Keywords.AddNew("ArmorTypeFPVLight");
        master.Keywords.AddNew("ArmorTypeFreefallLeft");
        var searchlight = master.Armors.AddNew("SearchLightArmor");
        searchlight.Keywords = [hat.ToLink(), light.ToLink()];
        var modlist = new TestModlist(GameRelease.Fallout4, master);

        var traits = BuiltPatchers.Open("vanilla", modlist).Traits.Where(t => t.Info.Category == "Armor type").ToList();

        traits.Select(t => (t.Info.Name, t.Info.ExclusiveGroup)).ShouldBe([("ArmorTypeHat", "ArmorType"), ("ArmorTypeHelmet", "ArmorType"), ("ArmorTypePower", "ArmorType")]);
        traits.Single(t => t.Info.Name == "ArmorTypeHelmet").Expand(modlist.Context(searchlight)).ShouldBe(
        [
            new Edit(searchlight.FormKey, new RemoveKeyword(new KeywordForm(hat.FormKey))),
            new Edit(searchlight.FormKey, new AddKeyword(new KeywordForm(helmet.FormKey))),
        ]);
    }

    [Fact]
    public void OffersFallout4Families()
    {
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        master.Keywords.AddNew("ObjectTypeArmor");
        master.Keywords.AddNew("dn_HasBarrel_Long");
        master.Keywords.AddNew("DLC04_dn_armor_Disciples");
        master.Keywords.AddNew("ccBGSFO4046_dn_TesCan");
        master.Keywords.AddNew("ma_armor_Leather_Arm");
        master.Keywords.AddNew("DLC04_ma_HandmadeAssaultRifle");
        master.Keywords.AddNew("cc_ma_Pipboy");
        ModAssociations(master);
        master.Keywords.AddNew("ma_Untyped");

        var session = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.Fallout4, master));

        session.Traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category)).ShouldBe(
        [
            ("ObjectTypeArmor", "Armor", "Object type"),
            ("DLC04_ma_HandmadeAssaultRifle", "Handmade Assault Rifle", "Mod association"),
            ("cc_ma_Pipboy", "Pipboy", "Mod association"),
            ("ma_armor_Leather_Arm", "Armor Leather Arm", "Mod association"),
            ("DLC04_dn_armor_Disciples", "Armor Disciples", "Instance naming"),
            ("ccBGSFO4046_dn_TesCan", "Tes Can", "Instance naming"),
            ("dn_HasBarrel_Long", "Has Barrel Long", "Instance naming"),
        ]);
    }

    [Fact]
    public void OffersSkyrimsGiftJobImmunityHearthfireAndFistsKeywordsOnTheRecordsTheyAreFor()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "PerkFistsEbony", "PerkFistsSteelPlate", "GiftThiefSpecial", "BYOHHouseCraftingCategoryShelf", "JobInnkeeper",
            "ImmuneParalysis", "MagicNoReanimate", "NoSoulTrap", "NoDetectLife", "WeapMaterialSteel", "CWOwner", "WIGamesHorseKeyword" })
        {
            master.Keywords.AddNew(id);
        }
        var arrow = master.Ammunitions.AddNew("Arrow");
        var gauntlets = master.Armors.AddNew("Gauntlets");
        var potion = master.Ingestibles.AddNew("Potion");
        var plank = master.MiscItems.AddNew("Plank");
        var innkeeper = master.Npcs.AddNew("Innkeeper");
        var draugr = master.Races.AddNew("Draugr");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);

        var traits = BuiltPatchers.Open("vanilla", modlist).Traits;

        traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category, t.Info.ExclusiveGroup)).ShouldBe(
        [
            ("WeapMaterialSteel", "Steel", "Weapon material", "WeaponMaterial"),
            ("PerkFistsEbony", "Ebony", "Fists perk", "FistsPerk"),
            ("PerkFistsSteelPlate", "Steel Plate", "Fists perk", "FistsPerk"),
            ("GiftThiefSpecial", "Thief Special", "Follower gift", null),
            ("BYOHHouseCraftingCategoryShelf", "Shelf", "Hearthfire category", null),
            ("JobInnkeeper", "Innkeeper", "Job", null),
            ("ImmuneParalysis", "Paralysis", "Immunity", null),
            ("MagicNoReanimate", "Reanimate", "Immunity", null),
            ("NoDetectLife", "No Detect Life", "Immunity", null),
            ("NoSoulTrap", "No Soul Trap", "Immunity", null),
        ]);
        var contexts = new IRecordContext[] { modlist.Context(arrow), modlist.Context(gauntlets), modlist.Context(potion), modlist.Context(plank), modlist.Context(innkeeper), modlist.Context(draugr) };
        traits.ToDictionary(t => t.Info.Name, t => string.Join(",", contexts.Where(t.AppliesTo).Select(c => c.RecordType))).ShouldBe(new Dictionary<string, string>
        {
            ["WeapMaterialSteel"] = "Ammunition",
            ["PerkFistsEbony"] = "Armor",
            ["PerkFistsSteelPlate"] = "Armor",
            ["GiftThiefSpecial"] = "Ingestible,MiscItem",
            ["BYOHHouseCraftingCategoryShelf"] = "MiscItem",
            ["JobInnkeeper"] = "Npc",
            ["ImmuneParalysis"] = "Npc,Race",
            ["MagicNoReanimate"] = "Npc,Race",
            ["NoDetectLife"] = "Npc,Race",
            ["NoSoulTrap"] = "Npc,Race",
        }, ignoreOrder: true);
    }

    [Fact]
    public void FoldsSkyrimFurnitureAndWorkbenchKeywordsIntoAdvanced()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "JobFarmer", "FurnitureBedRoll", "CraftingSmithingForge", "isBlacksmithAnvil" })
        {
            master.Keywords.AddNew(id);
        }
        var anvil = master.Furniture.AddNew("Anvil");
        var dragonborn = new Skyrim.SkyrimMod(ModKey.FromFileName("Dragonborn.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        dragonborn.Keywords.AddNew("DLC2CraftingSmithingSkaalForge");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master, dragonborn);

        var session = BuiltPatchers.Open("vanilla", modlist);

        var behaviour = session.Traits.Where(t => t.Info.Category is "Furniture" or "Workbench").ToList();
        behaviour.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category)).ShouldBe(
        [
            ("FurnitureBedRoll", "Bed Roll", "Furniture"),
            ("CraftingSmithingForge", "Smithing Forge", "Workbench"),
            ("DLC2CraftingSmithingSkaalForge", "Smithing Skaal Forge", "Workbench"),
            ("isBlacksmithAnvil", "Anvil", "Workbench"),
        ]);
        behaviour.ShouldAllBe(t => t.AppliesTo(modlist.Context(anvil)));
        var root = session.Layout.ShouldBeOfType<TraitSection>();
        Sole(root.Children[0], "Job").ShouldBeOfType<TraitCheckboxes>();
        var advanced = root.Children[^1].ShouldBeOfType<TraitSection>();
        (advanced.Name, advanced.Collapsed).ShouldBe(("Advanced", true));
        advanced.Children.Select(c => c.Name).ShouldBe(["Furniture", "Workbench"]);
        advanced.Children.ShouldAllBe(c => Sole(c, c.Name!) is TraitCheckboxes);
    }

    [Fact]
    public void OffersFallout4WeaponArmorAndChemKeywordsWithAnimationsAndSoundsAsAdvanced()
    {
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        foreach (var id in new[] { "QuickkeyGun", "QuickkeyMelee", "VATSWeaponLaserBeam", "modskill_EnergyGuns", "usePowerArmorFrameRaider", "ccQDRFO4001_usePowerArmorFrameAI",
            "isPowerArmorFrame", "AddictionKeywordJet", "CA_ObjType_ChemBad", "UnscrappableObject", "playerCannotEquip", "NoRicochet", "AnimHelmetCoversMouth",
            "AnimsGripPistol", "AnimFurnChairSitAnims" })
        {
            master.Keywords.AddNew(id);
        }
        master.Keywords.AddNew("s_IronSightsRifle").Type = Fallout4.Keyword.TypeEnum.Sound;
        master.Keywords.AddNew("ccFRSFO4003_s_40_RifleFuturistic").Type = Fallout4.Keyword.TypeEnum.Sound;
        master.Keywords.AddNew("s_Untyped");
        var pistol = master.Weapons.AddNew("Pistol");
        var helmet = master.Armors.AddNew("Helmet");
        var jet = master.Ingestibles.AddNew("Jet");
        var junk = master.MiscItems.AddNew("Junk");
        var modlist = new TestModlist(GameRelease.Fallout4, master);

        var session = BuiltPatchers.Open("vanilla", modlist);

        session.Traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category, t.Info.ExclusiveGroup)).ShouldBe(
        [
            ("QuickkeyGun", "Gun", "Quickkey", "Quickkey"),
            ("QuickkeyMelee", "Melee", "Quickkey", "Quickkey"),
            ("VATSWeaponLaserBeam", "Laser Beam", "VATS", null),
            ("modskill_EnergyGuns", "Energy Guns", "Mod skill", null),
            ("ccQDRFO4001_usePowerArmorFrameAI", "AI", "Power armor", null),
            ("usePowerArmorFrameRaider", "Raider", "Power armor", null),
            ("isPowerArmorFrame", "Is Power Armor Frame", "Power armor", null),
            ("AddictionKeywordJet", "Jet", "Addiction", null),
            ("CA_ObjType_ChemBad", "Chem Bad", "Companion reaction", null),
            ("UnscrappableObject", "Unscrappable Object", "Other", null),
            ("NoRicochet", "No Ricochet", "Other", null),
            ("playerCannotEquip", "Player Cannot Equip", "Other", null),
            ("AnimHelmetCoversMouth", "Anim Helmet Covers Mouth", "Other", null),
            ("AnimsGripPistol", "Grip Pistol", "Animations", null),
            ("ccFRSFO4003_s_40_RifleFuturistic", "40 Rifle Futuristic", "Sound", null),
            ("s_IronSightsRifle", "Iron Sights Rifle", "Sound", null),
        ]);
        var contexts = new IRecordContext[] { modlist.Context(pistol), modlist.Context(helmet), modlist.Context(jet), modlist.Context(junk) };
        session.Traits.ToDictionary(t => t.Info.Name, t => string.Join(",", contexts.Where(t.AppliesTo).Select(c => c.RecordType))).ShouldBe(new Dictionary<string, string>
        {
            ["QuickkeyGun"] = "Weapon",
            ["QuickkeyMelee"] = "Weapon",
            ["VATSWeaponLaserBeam"] = "Weapon",
            ["modskill_EnergyGuns"] = "Weapon",
            ["ccQDRFO4001_usePowerArmorFrameAI"] = "Armor",
            ["usePowerArmorFrameRaider"] = "Armor",
            ["isPowerArmorFrame"] = "Armor",
            ["AddictionKeywordJet"] = "Ingestible",
            ["CA_ObjType_ChemBad"] = "Weapon,Armor,Ingestible,MiscItem",
            ["UnscrappableObject"] = "Weapon,Armor,Ingestible,MiscItem",
            ["NoRicochet"] = "Weapon,Armor",
            ["playerCannotEquip"] = "Weapon,Armor",
            ["AnimHelmetCoversMouth"] = "Armor",
            ["AnimsGripPistol"] = "Weapon",
            ["ccFRSFO4003_s_40_RifleFuturistic"] = "Weapon",
            ["s_IronSightsRifle"] = "Weapon",
        }, ignoreOrder: true);
        var advanced = session.Layout.ShouldBeOfType<TraitSection>().Children[^1].ShouldBeOfType<TraitSection>();
        (advanced.Name, advanced.Collapsed).ShouldBe(("Advanced", true));
        advanced.Children.Select(c => c.Name).ShouldBe(["Animations", "Sound"]);
        advanced.Children.ShouldAllBe(c => Sole(c, c.Name!) is TraitCheckboxes);
    }

    [Fact]
    public void OffersInstanceNamingAndFeaturedItemOnArmorAndWeaponModsButNotNpcMods()
    {
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        master.Keywords.AddNew("dn_HasScope");
        master.Keywords.AddNew("FeaturedItem");
        var weaponMod = new Fallout4.WeaponModification(master) { EditorID = "mod_Scope" };
        var npcMod = new Fallout4.NpcModification(master) { EditorID = "mod_Bot" };
        master.ObjectModifications.Add(weaponMod);
        master.ObjectModifications.Add(npcMod);
        var modlist = new TestModlist(GameRelease.Fallout4, master);

        var traits = BuiltPatchers.Open("vanilla", modlist).Traits.Where(t => t.Info.Name is "dn_HasScope" or "FeaturedItem").ToList();

        traits.Count.ShouldBe(2);
        traits.ShouldAllBe(t => t.AppliesTo(modlist.Context(weaponMod)));
        traits.ShouldAllBe(t => !t.AppliesTo(modlist.Context(npcMod)));
    }

    [Fact]
    public void OffersEveryWorkbenchTheLoadOrdersRecipesAreCraftedAtAsOneChoiceForARecipe()
    {
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        var chem = master.Keywords.AddNew("WorkbenchChemlab");
        master.Keywords.AddNew("WorkbenchUnused");
        var stim = master.ConstructibleObjects.AddNew("co_Stimpak");
        stim.WorkbenchKeyword.SetTo(chem);
        var eco = new Fallout4.Fallout4Mod(ModKey.FromFileName("Dank_ECO.esp"), Fallout4.Fallout4Release.Fallout4);
        var ammo = eco.Keywords.AddNew("ECO_BenchUW_AmmoStation");
        eco.ConstructibleObjects.AddNew("co_ECO_Ammo").WorkbenchKeyword.SetTo(ammo);
        var weapon = master.Weapons.AddNew("Pistol");
        var modlist = new TestModlist(GameRelease.Fallout4, master, eco);

        var session = BuiltPatchers.Open("vanilla", modlist);
        var benches = session.Traits.Where(t => t.Info.Category == "Crafted at").ToList();

        benches.Select(t => (t.Info.DisplayName, t.Info.ExclusiveGroup)).ShouldBe([("ECO Bench UW Ammo Station", "CraftedAt"), ("Workbench Chemlab", "CraftedAt")]);
        var toAmmo = benches.Single(t => t.Info.Description == "ECO_BenchUW_AmmoStation");
        toAmmo.AppliesTo(modlist.Context(weapon)).ShouldBeFalse();
        DeclaredTypes.ShouldCover(toAmmo, modlist, master, eco);
        toAmmo.IsPresent(modlist.Context(stim)).ShouldBeFalse();
        benches.Single(t => t.Info.Description == "WorkbenchChemlab").IsPresent(modlist.Context(stim)).ShouldBeTrue();
        toAmmo.Expand(modlist.Context(stim)).ShouldBe([new Edit(stim.FormKey, new SetLink(RecordLink.WorkbenchKeyword, ammo.FormKey))]);
        Sole(session.Layout.ShouldBeOfType<TraitSection>().Children.Single(s => s.Name == "Crafted at"), "Crafted at").ShouldBeOfType<TraitSelect>().Traits.Count.ShouldBe(2);
    }

    [Fact]
    public void SuggestsFromTheItemsDataAlwaysAndItsMaterialFromItsNameOnlyWhenTheMaterialTypeRuns()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        string[] ids = ["ArmorHeavy", "ArmorClothing", "ArmorCuirass", "ClothingBody", "ArmorMaterialIron", "ArmorMaterialIronBanded", "VendorItemArmor",
            "WeapTypeWarhammer", "WeapTypeBattleaxe", "WeapMaterialSteel", "VendorItemWeapon"];
        foreach (var id in ids)
        {
            master.Keywords.AddNew(id);
        }
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.Name = "Iron Banded Cuirass";
        cuirass.BodyTemplate = new Skyrim.BodyTemplate { ArmorType = Skyrim.ArmorType.HeavyArmor, FirstPersonFlags = Skyrim.BipedObjectFlag.Body };
        var hammer = master.Weapons.AddNew("Hammer");
        hammer.Name = "Steel Warhammer";
        hammer.Data = new Skyrim.WeaponData { AnimationType = Skyrim.WeaponAnimationType.TwoHandAxe };
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var recipes = BuiltPatchers.Open("vanilla", modlist).Recipes;
        var recipe = recipes.Single(r => r.Info.Name == "suggest");
        var material = recipes.Single(r => r.Info.Name == "material");

        recipe.Type.ShouldBeNull();
        recipe.RecordTypes.ShouldBe(["Ammunition", "Armor", "Book", "Ingestible", "Key", "MiscItem", "Scroll", "SoulGem", "Weapon"], ignoreOrder: true);
        recipe.Suggest(modlist.Context(cuirass), RecipeAsks.Shown()).Select(s => (s.Trait, s.Reason)).ShouldBe(
        [
            ("vanilla:ArmorHeavy", "Armor type is HeavyArmor"),
            ("vanilla:ArmorCuirass", "Covers the Body slot"),
            ("vanilla:VendorItemArmor", "Armor"),
        ]);
        recipe.Suggest(modlist.Context(cuirass), RecipeAsks.Run()).Select(s => s.Trait).ShouldNotContain("vanilla:ArmorMaterialIronBanded");
        recipe.Suggest(modlist.Context(hammer), RecipeAsks.Run("vanilla:VendorItemWeapon")).Select(s => s.Trait).ShouldBe(["vanilla:WeapTypeWarhammer"]);
        recipe.Traits.ShouldBe(ids.Where(id => !id.Contains("Material", StringComparison.Ordinal)).Select(id => $"vanilla:{id}"), ignoreOrder: true);
        (material.Type.ShouldNotBeNull().Id, material.Type.DisplayName).ShouldBe(("vanilla:material", "Material From Name"));
        material.Suggest(modlist.Context(cuirass), RecipeAsks.Shown()).ShouldBeEmpty();
        material.Suggest(modlist.Context(cuirass), RecipeAsks.Run()).Select(s => (s.Trait, s.Reason)).ShouldBe([("vanilla:ArmorMaterialIronBanded", "Name contains \"Iron Banded\"")]);
        material.Suggest(modlist.Context(hammer), RecipeAsks.Run()).Select(s => s.Trait).ShouldBe(["vanilla:WeapMaterialSteel"]);
        material.Traits.ShouldBe(["vanilla:ArmorMaterialIron", "vanilla:ArmorMaterialIronBanded", "vanilla:WeapMaterialSteel"], ignoreOrder: true);
    }

    [Theory]
    [InlineData("Stalhrim")]
    [InlineData("Nordic")]
    public void ADragonbornWeaponIsSuggestedItsMaterial(string material)
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Dragonborn.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        master.Keywords.AddNew($"DLC2WeaponMaterial{material}");
        var sword = master.Weapons.AddNew("Sword");
        sword.Name = $"{material} Sword";
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);

        BuiltPatchers.Open("vanilla", modlist).Recipes.Single(r => r.Info.Name == "material")
            .Suggest(modlist.Context(sword), RecipeAsks.Run()).Select(s => s.Trait).ShouldBe([$"vanilla:DLC2WeaponMaterial{material}"]);
    }

    [Fact]
    public void PicksAMaterialsLightOrHeavyVariantByTheWeightKeywordAsEditedElseTheArmorType()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "ArmorHeavy", "ArmorLight", "DLC2ArmorMaterialStalhrimLight", "DLC2ArmorMaterialStalhrimHeavy" })
        {
            master.Keywords.AddNew(id);
        }
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.Name = "Stalhrim Cuirass";
        cuirass.BodyTemplate = new Skyrim.BodyTemplate { ArmorType = Skyrim.ArmorType.LightArmor, FirstPersonFlags = Skyrim.BipedObjectFlag.Body };
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var material = BuiltPatchers.Open("vanilla", modlist).Recipes.Single(r => r.Info.Name == "material");
        var heavy = new Edit(cuirass.FormKey, new AddKeyword(new KeywordForm(master.Keywords.Single(k => k.EditorID == "ArmorHeavy").FormKey)));

        material.Suggest(modlist.Context(cuirass), RecipeAsks.Run()).Select(s => s.Trait).ShouldBe(["vanilla:DLC2ArmorMaterialStalhrimLight"]);
        material.Suggest(EffectiveContext.Of(modlist.Context(cuirass), [heavy], modlist), RecipeAsks.Run()).Select(s => s.Trait).ShouldBe(["vanilla:DLC2ArmorMaterialStalhrimHeavy"]);
    }

    [Fact]
    public void SuggestsJewelryAndItsWeightClassOnlyWhenNoArmorPieceSlotIsCovered()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "ArmorHeavy", "ArmorLight", "ArmorClothing", "ArmorJewelry", "ArmorHelmet", "ArmorGauntlets", "ClothingBody", "ClothingCirclet", "ClothingRing",
            "ClothingNecklace", "VendorItemArmor", "VendorItemClothing", "VendorItemJewelry" })
        {
            master.Keywords.AddNew(id);
        }
        Skyrim.Armor Armor(string id, Skyrim.ArmorType type, Skyrim.BipedObjectFlag slots)
        {
            var armor = master.Armors.AddNew(id);
            armor.BodyTemplate = new Skyrim.BodyTemplate { ArmorType = type, FirstPersonFlags = slots };
            return armor;
        }
        var helmet = Armor("Helmet", Skyrim.ArmorType.HeavyArmor, Skyrim.BipedObjectFlag.Hair | Skyrim.BipedObjectFlag.Circlet);
        var gloves = Armor("Gloves", Skyrim.ArmorType.LightArmor, Skyrim.BipedObjectFlag.Hands | Skyrim.BipedObjectFlag.Ring);
        var robes = Armor("Robes", Skyrim.ArmorType.Clothing, Skyrim.BipedObjectFlag.Body | Skyrim.BipedObjectFlag.Amulet);
        var circlet = Armor("Circlet", Skyrim.ArmorType.Clothing, Skyrim.BipedObjectFlag.Circlet);
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var recipe = BuiltPatchers.Open("vanilla", modlist).Recipes.Single(r => r.Info.Name == "suggest");
        IEnumerable<string> Suggested(Skyrim.Armor armor) => recipe.Suggest(modlist.Context(armor), RecipeAsks.Shown()).Select(s => s.Trait);

        Suggested(helmet).ShouldBe(["vanilla:ArmorHeavy", "vanilla:ArmorHelmet", "vanilla:VendorItemArmor"]);
        Suggested(gloves).ShouldBe(["vanilla:ArmorLight", "vanilla:ArmorGauntlets", "vanilla:VendorItemArmor"]);
        Suggested(robes).ShouldBe(["vanilla:ArmorClothing", "vanilla:ClothingBody", "vanilla:VendorItemClothing"]);
        Suggested(circlet).ShouldBe(["vanilla:ArmorJewelry", "vanilla:ClothingCirclet", "vanilla:VendorItemJewelry"]);
    }

    [Fact]
    public void SuggestsFromTheSlotsTheProjectGivesAnArmorNotTheOnesItsPluginGave()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "ClothingBody", "ClothingRing", "VendorItemClothing", "VendorItemJewelry" })
        {
            master.Keywords.AddNew(id);
        }
        var ring = master.Armors.AddNew("Band");
        ring.BodyTemplate = new Skyrim.BodyTemplate { ArmorType = Skyrim.ArmorType.Clothing, FirstPersonFlags = Skyrim.BipedObjectFlag.Ring };
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var recipe = BuiltPatchers.Open("vanilla", modlist).Recipes.Single(r => r.Info.Name == "suggest");
        var context = modlist.Context(ring);
        var moved = Contract.Edits.EffectiveContext.Of(context, [new Edit(ring.FormKey, new AddBipedSlot(32)), new Edit(ring.FormKey, new RemoveBipedSlot(36))], modlist);

        recipe.Suggest(context, RecipeAsks.Shown()).Select(s => s.Trait).ShouldContain("vanilla:ClothingRing");
        recipe.Suggest(moved, RecipeAsks.Shown()).Select(s => s.Trait).ShouldBe(["vanilla:ClothingBody", "vanilla:VendorItemClothing"]);
    }

    [Fact]
    public void SuggestsAVendorKeywordForAnItemWithoutAnyByTheKindOfItsRecord()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "VendorItemArrow", "VendorItemBook", "VendorItemKey", "VendorItemScroll", "VendorItemSoulGem", "VendorItemSpellTome" })
        {
            master.Keywords.AddNew(id);
        }
        var bound = master.Keywords.AddNew("WeapTypeBoundArrow");
        var artifact = master.Keywords.AddNew("VendorItemDaedricArtifact");
        var mod = new Skyrim.SkyrimMod(ModKey.FromFileName("Mod.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var powder = mod.Keywords.AddNew("MOD_VendorItem_Powder");
        var arrow = mod.Ammunitions.AddNew("Arrow");
        var boundArrow = mod.Ammunitions.AddNew("BoundArrow");
        boundArrow.Keywords = [bound.ToLink()];
        var trapArrow = mod.Ammunitions.AddNew("TrapArrow");
        trapArrow.Flags |= Skyrim.Ammunition.Flag.NonPlayable;
        var key = mod.Keys.AddNew("Key");
        var unnamed = mod.Keys.AddNew("Unnamed");
        var scroll = mod.Scrolls.AddNew("Scroll");
        var thrown = mod.Scrolls.AddNew("Thrown");
        thrown.Keywords = [powder.ToLink()];
        var gem = mod.SoulGems.AddNew("Gem");
        var star = mod.SoulGems.AddNew("Star");
        star.Keywords = [artifact.ToLink()];
        var tome = mod.Books.AddNew("Tome");
        tome.Teaches = new Skyrim.BookSpell { Spell = mod.Spells.AddNew("Spell").ToLink() };
        var novel = mod.Books.AddNew("Novel");
        (arrow.Name, boundArrow.Name, trapArrow.Name, key.Name, scroll.Name) = ("Arrow", "Bound Arrow", "Trap Arrow", "Key", "Scroll");
        (thrown.Name, gem.Name, star.Name, tome.Name, novel.Name) = ("Powder", "Gem", "Star", "Tome", "Novel");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master, mod);
        var session = BuiltPatchers.Open("vanilla", modlist);
        var recipe = session.Recipes.Single(r => r.Info.Name == "suggest");
        IEnumerable<string> Suggested(IMajorRecordGetter record) => recipe.Suggest(modlist.Context(record), RecipeAsks.Shown()).Select(s => s.Trait);

        Suggested(arrow).ShouldBe(["vanilla:VendorItemArrow"]);
        Suggested(key).ShouldBe(["vanilla:VendorItemKey"]);
        Suggested(scroll).ShouldBe(["vanilla:VendorItemScroll"]);
        Suggested(gem).ShouldBe(["vanilla:VendorItemSoulGem"]);
        Suggested(tome).ShouldBe(["vanilla:VendorItemBook", "vanilla:VendorItemSpellTome"]);
        foreach (var none in new IMajorRecordGetter[] { boundArrow, trapArrow, unnamed, thrown, star, novel })
        {
            Suggested(none).ShouldBeEmpty(none.EditorID);
        }
    }

    [Fact]
    public void SuggestsAVendorKeywordForAnIngestibleWithoutAnyByItsFlagsAndNameButNoneForAMenuItem()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "VendorItemFood", "VendorItemFoodRaw", "VendorItemPoison", "VendorItemPotion" })
        {
            master.Keywords.AddNew(id);
        }
        var potionKeyword = master.Keywords.First(k => k.EditorID == "VendorItemPotion");
        var mod = new Skyrim.SkyrimMod(ModKey.FromFileName("Mod.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var tool = mod.Keywords.AddNew("MOD_Tool");
        Skyrim.Ingestible Item(string editorId, string name, Skyrim.Ingestible.Flag flags, uint value = 5)
        {
            var item = mod.Ingestibles.AddNew(editorId);
            (item.Name, item.Flags, item.Value, item.Weight) = (name, flags, value, 0.5f);
            return item;
        }
        var food = Skyrim.Ingestible.Flag.FoodItem;
        var poison = Item("Poison", "Deathbell Poison", Skyrim.Ingestible.Flag.Poison);
        var potion = Item("Potion", "Potion of Healing", 0);
        var bread = Item("Bread", "Bread", food);
        var beef = Item("Beef", "Raw Beef", food);
        var leg = Item("Leg", "Uncooked Rabbit Leg", food);
        var berry = Item("Berry", "Strawberry", food);
        var menu = Item("Menu", "Follower Menu", 0, value: 0);
        menu.Weight = 0;
        var kit = Item("Kit", "Repair Kit", 0, value: 0);
        kit.Weight = 0;
        kit.Keywords = [tool.ToLink()];
        var sold = Item("Sold", "Elixir", 0);
        sold.Keywords = [potionKeyword.ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, master, mod);
        var recipe = BuiltPatchers.Open("vanilla", modlist).Recipes.Single(r => r.Info.Name == "suggest");
        IEnumerable<string> Suggested(IMajorRecordGetter record) => recipe.Suggest(modlist.Context(record), RecipeAsks.Shown()).Select(s => s.Trait);

        Suggested(poison).ShouldBe(["vanilla:VendorItemPoison"]);
        Suggested(potion).ShouldBe(["vanilla:VendorItemPotion"]);
        Suggested(bread).ShouldBe(["vanilla:VendorItemFood"]);
        Suggested(beef).ShouldBe(["vanilla:VendorItemFoodRaw"]);
        Suggested(leg).ShouldBe(["vanilla:VendorItemFoodRaw"]);
        Suggested(berry).ShouldBe(["vanilla:VendorItemFood"]);
        Suggested(kit).ShouldBe(["vanilla:VendorItemPotion"]);
        Suggested(menu).ShouldBeEmpty();
        Suggested(sold).ShouldBeEmpty();
    }

    [Fact]
    public void SuggestsAMiscItemTheVendorKeywordTheItemModelIsSureOfAndNoneWhereItIsLessSure()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in ItemModel.Shipped.Vendor.Classes)
        {
            master.Keywords.AddNew(id);
        }
        var mod = new Skyrim.SkyrimMod(ModKey.FromFileName("Mod.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        Skyrim.MiscItem Item(string editorId, string name, string mesh, uint value, float weight)
        {
            var item = mod.MiscItems.AddNew(editorId);
            (item.Name, item.Value, item.Weight) = (name, value, weight);
            item.Model = new Skyrim.Model { File = mesh };
            return item;
        }
        var gem = Item("GemSmithsonite", "Smithsonite", @"clutter\gemstones\smithsonite.nif", 285, 0.1f);
        var lantern = Item("Lantern01", "Lantern", @"Clutter\Common\CandleLantern01.nif", 1, 2);
        var claw = Item("dunSkuldafnDiamondClaw", "Diamond Claw", @"Clutter\Ruins\RuinsDragonClawDiamond.nif", 1000, 0.5f);
        var sold = Item("GemSold", "Smithsonite", @"clutter\gemstones\smithsonite.nif", 285, 0.1f);
        sold.Keywords = [master.Keywords.First(k => k.EditorID == "VendorItemClutter").ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, master, mod);
        (modlist.Placed[gem.FormKey], modlist.Placed[lantern.FormKey], modlist.Placed[claw.FormKey], modlist.Quests[claw.FormKey]) = (2, 739, 2, 1);
        var recipe = BuiltPatchers.Open("vanilla", modlist).Recipes.Single(r => r.Info.Name == "suggest");
        IReadOnlyList<(string Trait, string Reason)> Suggested(IMajorRecordGetter record) =>
            [.. recipe.Suggest(modlist.Context(record), RecipeAsks.Shown()).Select(s => (s.Trait, s.Reason))];

        Suggested(gem).ShouldHaveSingleItem().Trait.ShouldBe("vanilla:VendorItemGem");
        Suggested(gem)[0].Reason.ShouldEndWith(" likely, based on similar items");
        Suggested(lantern).ShouldHaveSingleItem().Trait.ShouldBe("vanilla:VendorItemClutter");
        Suggested(claw).ShouldBeEmpty();
        Suggested(sold).ShouldBeEmpty();
        ItemModel.Shipped.Vendor.Classes.ShouldAllBe(c => recipe.Traits.Contains($"vanilla:{c}"));
    }

    [Fact]
    public void ASpellTomeKeepsItsBookVendorKeyword()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var book = master.Keywords.AddNew("VendorItemBook");
        var recipe = master.Keywords.AddNew("VendorItemRecipe");
        var spell = master.Keywords.AddNew("VendorItemSpellTome");
        var tome = master.Books.AddNew("Tome");
        tome.Keywords = [book.ToLink(), recipe.ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);

        BuiltPatchers.Open("vanilla", modlist).Traits.Single(t => t.Info.Name == "VendorItemSpellTome").Expand(modlist.Context(tome)).ShouldBe(
        [
            new Edit(tome.FormKey, new RemoveKeyword(new KeywordForm(recipe.FormKey))),
            new Edit(tome.FormKey, new AddKeyword(new KeywordForm(spell.FormKey))),
        ]);
    }

    [Fact]
    public void SuggestsFallout4ObjectTypesOnlyWhereVanillaUsesThemConsistently()
    {
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        master.Keywords.AddNew("ObjectTypeArmor");
        master.Keywords.AddNew("ObjectTypeWeapon");
        master.Keywords.AddNew("ArmorBodyPartRing");
        var ring = master.Armors.AddNew("Ring");
        ring.BipedBodyTemplate = new Fallout4.BipedBodyTemplate { FirstPersonFlags = Fallout4.BipedObjectFlag.Ring };
        var pistol = master.Weapons.AddNew("Pistol");
        pistol.Name = "10mm Pistol";
        var hidden = master.Weapons.AddNew("CreatureClaw");
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        var recipe = BuiltPatchers.Open("vanilla", modlist).Recipes.ShouldHaveSingleItem();

        recipe.Suggest(modlist.Context(ring), RecipeAsks.Shown()).Select(s => s.Trait).ShouldBeEmpty();
        recipe.Suggest(modlist.Context(pistol), RecipeAsks.Shown()).Select(s => s.Trait).ShouldBe(["vanilla:ObjectTypeWeapon"]);
        recipe.Suggest(modlist.Context(hidden), RecipeAsks.Shown()).Select(s => s.Trait).ShouldBeEmpty();
        recipe.Suggest(Renamed(hidden, "Claw"), RecipeAsks.Shown()).Select(s => s.Trait).ShouldBe(["vanilla:ObjectTypeWeapon"]);
        recipe.Suggest(Renamed(pistol, ""), RecipeAsks.Shown()).Select(s => s.Trait).ShouldBeEmpty();

        EffectiveContext Renamed(Fallout4.Weapon weapon, string name) => EffectiveContext.Of(modlist.Context(weapon), [new Edit(weapon.FormKey, new SetName(name))], modlist);
    }

    // the type every Fallout 4 mod association keyword carries
    private static void ModAssociations(Fallout4.Fallout4Mod mod)
    {
        foreach (var keyword in mod.Keywords.Where(k => k.EditorID!.Contains("ma_", StringComparison.Ordinal)))
        {
            keyword.Type = Fallout4.Keyword.TypeEnum.ModAssociation;
        }
    }

    // a category's card, and the one node in it
    private static TraitNode Sole(TraitNode card, string name)
    {
        var section = card.ShouldBeOfType<TraitSection>();
        (section.Name, section.Card).ShouldBe((name, true));
        return section.Children.ShouldHaveSingleItem();
    }
}
