// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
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

        var type = root.Children[0].ShouldBeOfType<TraitSelect>();
        (type.Name, type.WarnOnReplace, type.Traits.Count).ShouldBe(("Object type", true, 2));
        var armorType = root.Children[1].ShouldBeOfType<TraitSelect>();
        (armorType.Name, armorType.WarnOnReplace, armorType.Traits.Count).ShouldBe(("Armor type", true, 2));
        var mods = root.Children[2].ShouldBeOfType<TraitList>();
        (mods.Name, mods.WarnOnReplace, mods.Traits.Count).ShouldBe(("Mod association", false, Patchers.Kit.KeywordLayout.ListAbove + 1));
        var advanced = root.Children[^1].ShouldBeOfType<TraitSection>();
        (advanced.Name, advanced.Collapsed).ShouldBe(("Advanced", true));
        advanced.Children.ShouldHaveSingleItem().ShouldBeOfType<TraitCheckboxes>().Name.ShouldBe("Instance naming");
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

        var vendor = root.Children.ShouldHaveSingleItem().ShouldBeOfType<TraitSection>();
        var select = vendor.Children[0].ShouldBeOfType<TraitSelect>();
        select.Name.ShouldBe("Vendor");
        select.Traits.ShouldBe(["VendorItemArmor", "VendorItemClothing"]);
        var rest = vendor.Children[1].ShouldBeOfType<TraitCheckboxes>();
        rest.Name.ShouldBeNull();
        rest.Traits.ShouldBe(["VendorNoSale"]);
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
    public void SuggestsFromTheItemsDataAndNameButNotAgainstItsKeywords()
    {
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "ArmorHeavy", "ArmorClothing", "ArmorCuirass", "ClothingBody", "ArmorMaterialIron", "ArmorMaterialIronBanded", "VendorItemArmor",
            "WeapTypeWarhammer", "WeapTypeBattleaxe", "WeapMaterialSteel", "VendorItemWeapon" })
        {
            master.Keywords.AddNew(id);
        }
        var light = master.Keywords.AddNew("ArmorLight");
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.Name = "Iron Banded Cuirass";
        cuirass.BodyTemplate = new Skyrim.BodyTemplate { ArmorType = Skyrim.ArmorType.HeavyArmor, FirstPersonFlags = Skyrim.BipedObjectFlag.Body };
        cuirass.Keywords = [light.ToLink()];
        var hammer = master.Weapons.AddNew("Hammer");
        hammer.Name = "Steel Warhammer";
        hammer.Data = new Skyrim.WeaponData { AnimationType = Skyrim.WeaponAnimationType.TwoHandAxe };
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var recipe = BuiltPatchers.Open("vanilla", modlist).Recipes.ShouldHaveSingleItem();

        recipe.Suggest(modlist.Context(cuirass), new HashSet<string>()).Select(s => (s.Trait, s.Reason)).ShouldBe(
        [
            ("vanilla:ArmorCuirass", "Covers the Body slot"),
            ("vanilla:ArmorMaterialIronBanded", "Name contains \"Iron Banded\""),
            ("vanilla:VendorItemArmor", "Armor"),
        ]);
        recipe.Suggest(modlist.Context(hammer), new HashSet<string> { "vanilla:VendorItemWeapon" }).Select(s => s.Trait).ShouldBe(
            ["vanilla:WeapTypeWarhammer", "vanilla:WeapMaterialSteel"]);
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
        var recipe = BuiltPatchers.Open("vanilla", modlist).Recipes.ShouldHaveSingleItem();
        var context = modlist.Context(ring);
        var moved = Contract.Edits.EffectiveContext.Of(context, [new Edit(ring.FormKey, new AddBipedSlot(32)), new Edit(ring.FormKey, new RemoveBipedSlot(36))], modlist);

        recipe.Suggest(context, new HashSet<string>()).Select(s => s.Trait).ShouldContain("vanilla:ClothingRing");
        recipe.Suggest(moved, new HashSet<string>()).Select(s => s.Trait).ShouldBe(["vanilla:ClothingBody", "vanilla:VendorItemClothing"]);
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

        recipe.TraitsFor(modlist.Context(ring)).ShouldBeEmpty();
        recipe.TraitsFor(modlist.Context(pistol)).ShouldBe(["vanilla:ObjectTypeWeapon"]);
        recipe.TraitsFor(modlist.Context(hidden)).ShouldBeEmpty();
    }

    // the type every Fallout 4 mod association keyword carries
    private static void ModAssociations(Fallout4.Fallout4Mod mod)
    {
        foreach (var keyword in mod.Keywords.Where(k => k.EditorID!.Contains("ma_", StringComparison.Ordinal)))
        {
            keyword.Type = Fallout4.Keyword.TypeEnum.ModAssociation;
        }
    }
}
