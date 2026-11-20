// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.KeywordPacks;

public sealed class KeywordPacksPatcherTests
{
    [Fact]
    public void OffersAFrameworksKeywordsOnlyFromItsOwnPlugin()
    {
        var update = new Skyrim.SkyrimMod(ModKey.FromFileName("Update.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        update.Keywords.AddNew("WAF_ClothingCloak");
        var other = new Skyrim.SkyrimMod(ModKey.FromFileName("Other.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        other.Keywords.AddNew("WAF_Lookalike");

        var traits = BuiltPatchers.Open("packs", new TestModlist(GameRelease.SkyrimSE, update, other)).Traits;

        traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category, t.Info.Section, t.Info.Group))
            .ShouldBe([("WAF_ClothingCloak", "Clothing Cloak", "Weapons Armor Clothing & Clutter Fixes", "Other", "WACCF")]);
    }

    [Fact]
    public void AWaccfFistDamageOrProtectiveClothingLevelReplacesTheOneTheItemHasWhileTemperAndMaterialKeywordsAddUp()
    {
        var update = new Skyrim.SkyrimMod(ModKey.FromFileName("Update.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        string[] ids = ["WAF_PerkFists05", "WAF_PerkFists06", "WAF_ProtectiveClothingCCF_01", "WAF_ProtectiveClothingCCF_13", "WAF_TemperBonusSteelPerk", "WAF_TemperBonusElvenPerk", "WAF_TreatAsMaterialIron", "WAF_TreatAsMaterialSteel"];
        var keywords = ids.ToDictionary(id => id, id => update.Keywords.AddNew(id));
        var gloves = update.Armors.AddNew("Gloves");
        gloves.Keywords = [keywords["WAF_PerkFists05"].ToLink(), keywords["WAF_TemperBonusSteelPerk"].ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, update);

        var session = BuiltPatchers.Open("packs", modlist);
        var traits = session.Traits.ToDictionary(t => t.Info.Name);

        traits["WAF_PerkFists06"].Expand(modlist.Context(gloves)).Select(e => e.Change).ShouldBe(
            [new RemoveKeyword(new KeywordForm(keywords["WAF_PerkFists05"].FormKey)), new AddKeyword(new KeywordForm(keywords["WAF_PerkFists06"].FormKey))]);
        traits["WAF_TemperBonusElvenPerk"].Expand(modlist.Context(gloves)).Select(e => e.Change).ShouldBe([new AddKeyword(new KeywordForm(keywords["WAF_TemperBonusElvenPerk"].FormKey))]);
        traits["WAF_ProtectiveClothingCCF_13"].Info.ExclusiveGroup.ShouldBe(traits["WAF_ProtectiveClothingCCF_01"].Info.ExclusiveGroup);
        traits["WAF_ProtectiveClothingCCF_13"].Info.ExclusiveGroup.ShouldNotBe(traits["WAF_PerkFists05"].Info.ExclusiveGroup);
        traits["WAF_TemperBonusSteelPerk"].Info.ExclusiveGroup.ShouldBeNull();
        traits["WAF_TreatAsMaterialIron"].Info.ExclusiveGroup.ShouldBeNull();
        var waccf = session.Layout.ShouldBeOfType<TraitSection>().Children.ShouldHaveSingleItem().ShouldBeOfType<TraitSection>();
        waccf.Children.OfType<TraitSelect>().Select(s => (s.Name, string.Join(",", s.Traits))).ShouldBe(
            [("Perks", "WAF_PerkFists05,WAF_PerkFists06"), ("Protective clothing", "WAF_ProtectiveClothingCCF_01,WAF_ProtectiveClothingCCF_13")]);
    }

    [Fact]
    public void NamesKeywordsWhoseEditorIdsDoNotExplainThemAndLimitsThemToWhatTheyMark()
    {
        var ocf = new Skyrim.SkyrimMod(ModKey.FromFileName("OCF.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        ocf.Keywords.AddNew("OCF_HasEnchantmentT");
        var potion = ocf.Ingestibles.AddNew("Potion");
        var modlist = new TestModlist(GameRelease.SkyrimSE, ocf);

        var trait = BuiltPatchers.Open("packs", modlist).Traits.ShouldHaveSingleItem();

        (trait.Info.DisplayName, trait.Info.Category, trait.Info.Section).ShouldBe(("Enchanted", "Object Categorization Framework", "Other"));
        trait.Info.Description.ShouldBe("Armor or a weapon that carries an enchantment; OCF gives it to every enchanted one (OCF_HasEnchantmentT)");
        trait.AppliesTo(modlist.Context(potion)).ShouldBeFalse();
    }

    [Fact]
    public void SplitsOcfByTheWordAfterItsPrefixListingWordsFewKeywordsShareAndOddNamesUnderOther()
    {
        var ocf = new Skyrim.SkyrimMod(ModKey.FromFileName("OCF.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        string[] body = ["OCF_BodyCuirass", "OCF_BodyGown", "OCF_BodyRobe"];
        string[] material = ["OCF_MatDaedric", "OCF_MatEbony", "OCF_MatIron"];
        string[] other = ["OCF_123x", "OCF_HeadHat", "OCF_HeadHood"];
        foreach (var id in body.Concat(material).Concat(other))
        {
            ocf.Keywords.AddNew(id);
        }

        var session = BuiltPatchers.Open("packs", new TestModlist(GameRelease.SkyrimSE, ocf));

        session.Traits.ShouldAllBe(t => t.Info.Category == "Object Categorization Framework");
        session.Traits.Select(t => (t.Info.Name, t.Info.Section)).OrderBy(t => t.Name, StringComparer.Ordinal).ShouldBe(
            [.. body.Select(id => (id, (string?)"Body")).Concat(material.Select(id => (id, (string?)"Material"))).Concat(other.Select(id => (id, (string?)"Other")))
                .OrderBy(t => t.id, StringComparer.Ordinal)]);
        var ocfSection = session.Layout.ShouldBeOfType<TraitSection>().Children.ShouldHaveSingleItem().ShouldBeOfType<TraitSection>();
        ocfSection.Name.ShouldBe("Object Categorization Framework");
        ocfSection.Children.Select(c => (c.Name, string.Join(",", c.ShouldBeOfType<TraitCheckboxes>().Traits))).ShouldBe(
            [("Body", string.Join(",", body)), ("Material", string.Join(",", material)), ("Other", string.Join(",", other))]);
    }

    [Fact]
    public void OffersAFrameworksOwnKeywordWhereAnotherPluginsCopyWinsItsEditorId()
    {
        var update = new Skyrim.SkyrimMod(ModKey.FromFileName("Update.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var cloak = update.Keywords.AddNew("WAF_ClothingCloak");
        var other = new Skyrim.SkyrimMod(ModKey.FromFileName("Other.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        other.Keywords.AddNew("WAF_ClothingCloak");
        var armor = other.Armors.AddNew("Cloak");
        var modlist = new TestModlist(GameRelease.SkyrimSE, update, other);

        var trait = BuiltPatchers.Open("packs", modlist).Traits.ShouldHaveSingleItem();

        trait.Expand(modlist.Context(armor)).ShouldHaveSingleItem().Change.ShouldBe(new AddKeyword(new KeywordForm(cloak.FormKey)));
    }

    [Fact]
    public void OffersBoobiesKeywordsForKidToCreateWhileItsPluginIsActiveSplitByWhatTheyAreFor()
    {
        var boobies = new Skyrim.SkyrimMod(ModKey.FromFileName("BOOBIES_ImmersiveIcons.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var spear = boobies.Weapons.AddNew("IronSpear");
        var cuirass = boobies.Armors.AddNew("IronCuirass");
        var modlist = new TestModlist(GameRelease.SkyrimSE, boobies);

        var session = BuiltPatchers.Open("packs", modlist);

        session.Traits.Count.ShouldBe(148);
        session.Traits.Count(t => t.Info.Name.StartsWith("BoobiesArmor", StringComparison.Ordinal)).ShouldBe(114);
        session.Traits.Count(t => t.Info.Name.StartsWith("BoobiesWeapType", StringComparison.Ordinal)).ShouldBe(23);
        session.Traits.Count(t => t.Info.Name.StartsWith("BoobiesBookType", StringComparison.Ordinal)).ShouldBe(11);
        var trait = session.Traits.Single(t => t.Info.Name == "BoobiesWeapTypeSpear");
        (trait.Info.DisplayName, trait.Info.Category, trait.Info.Section, trait.Info.Group, trait.Info.GroupName, trait.Info.Missing).ShouldBe(("Spear", "B.O.O.B.I.E.S", "Weapon", "BOOBIES", "B.O.O.B.I.E.S", null));
        session.Traits.Single(t => t.Info.Name == "BoobiesArmorBraLight").Info.DisplayName.ShouldBe("Bra Light");
        trait.AppliesTo(modlist.Context(cuirass)).ShouldBeFalse();
        trait.Expand(modlist.Context(spear)).ShouldHaveSingleItem().Change.ShouldBe(new AddKeyword(new RuntimeKeyword("BoobiesWeapTypeSpear")));
        var boobiesSection = session.Layout.ShouldBeOfType<TraitSection>().Children.ShouldHaveSingleItem().ShouldBeOfType<TraitSection>();
        boobiesSection.Name.ShouldBe("B.O.O.B.I.E.S");
        boobiesSection.Children.Select(c => (c.GetType().Name, c.Name)).ShouldBe([(nameof(TraitList), "Armor"), (nameof(TraitList), "Weapon"), (nameof(TraitList), "Book")]);
    }

    [Fact]
    public void OffersKeywordsAModCreatesWithoutItOnlyWhenAskedNamingItsPlugin()
    {
        var other = new Skyrim.SkyrimMod(ModKey.FromFileName("Other.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var modlist = new TestModlist(GameRelease.SkyrimSE, other);

        BuiltPatchers.Open("packs", modlist).Traits.ShouldBeEmpty();

        modlist.OffersMissing = true;
        BuiltPatchers.Open("packs", modlist).Traits.Select(t => t.Info.Missing).Distinct()
            .ShouldBe(["BOOBIES_ImmersiveIcons.esp", "TaberuAnimation.esp", "FirstPersonInteractions.esp", "ImmersiveInteractions.esp"]);
    }

    [Fact]
    public void OffersACreatedKeywordAPluginDefinesAsThatPluginsKeyword()
    {
        var boobies = new Skyrim.SkyrimMod(ModKey.FromFileName("BOOBIES_ImmersiveIcons.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var weapons = new Skyrim.SkyrimMod(ModKey.FromFileName("Weapons.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var defined = weapons.Keywords.AddNew("BoobiesWeapTypeSpear");
        var spear = weapons.Weapons.AddNew("IronSpear");
        var modlist = new TestModlist(GameRelease.SkyrimSE, boobies, weapons);

        var traits = BuiltPatchers.Open("packs", modlist).Traits;

        traits.Count(t => t.Info.Name == "BoobiesWeapTypeSpear").ShouldBe(1);
        traits.Single(t => t.Info.Name == "BoobiesWeapTypeSpear").Expand(modlist.Context(spear)).ShouldHaveSingleItem().Change
            .ShouldBe(new AddKeyword(new KeywordForm(defined.FormKey)));
    }

    [Fact]
    public void OffersKcfsWeaponTypesOverTheModsKeywordsOfTheSameEditorIdAndTheModsWithoutIt()
    {
        var kcf = new Skyrim.SkyrimMod(ModKey.FromFileName("kcf.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var kcfSpear = kcf.Keywords.AddNew("WeapTypeSpear");
        kcf.Keywords.AddNew("ArmorShieldLarge");
        kcf.Keywords.AddNew("SpikeWorkaround");
        var ssm = new Skyrim.SkyrimMod(ModKey.FromFileName("SkyrimSpearMechanic.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var ssmSpear = ssm.Keywords.AddNew("WeapTypeSpear");
        ssm.Keywords.AddNew("WeapTypeJavelin");
        var spear = ssm.Weapons.AddNew("IronSpear");
        var shields = new Skyrim.SkyrimMod(ModKey.FromFileName("Ultra Shields.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        shields.Keywords.AddNew("ArmorTargeShield");
        var modlist = new TestModlist(GameRelease.SkyrimSE, kcf, ssm, shields);

        var traits = BuiltPatchers.Open("packs", modlist).Traits;

        traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category, t.Info.Group)).ShouldBe(
        [
            ("WeapTypeSpear", "Spear", "Weapon types", "KCF"),
            ("WeapTypeJavelin", "Javelin", "Weapon types", "SSM"),
            ("ArmorShieldLarge", "Shield Large", "Shield types", "KCF"),
            ("ArmorTargeShield", "Targe Shield", "Shield types", "UltraShields"),
        ]);
        traits[0].Expand(modlist.Context(spear)).ShouldHaveSingleItem().Change.ShouldBe(new AddKeyword(new KeywordForm(kcfSpear.FormKey)));
        var withoutKcf = new TestModlist(GameRelease.SkyrimSE, ssm);
        BuiltPatchers.Open("packs", withoutKcf).Traits.Single(t => t.Info.Name == "WeapTypeSpear").Expand(withoutKcf.Context(spear)).ShouldHaveSingleItem().Change
            .ShouldBe(new AddKeyword(new KeywordForm(ssmSpear.FormKey)));
    }

    [Fact]
    public void OffersHelmetTogglesHeadgearKindsOnArmorItsWorkaroundOnCharactersAndItsHeadgearPlacesOnLocations()
    {
        var toggle = new Skyrim.SkyrimMod(ModKey.FromFileName("Helmet Toggle 2.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        foreach (var id in new[] { "HT_ArmorHood", "HT_ArmorHelmetAlt", "HT_IgnoreHeadgear", "HT_DontManageThisItem", "HT_ApplyWorkaround", "HT_EquipHeadgearHere", "HT_UnequipHeadgearHere" })
        {
            toggle.Keywords.AddNew(id);
        }
        var hood = toggle.Armors.AddNew("Hood");
        var npc = toggle.Npcs.AddNew("Guard");
        var modlist = new TestModlist(GameRelease.SkyrimSE, toggle);

        var traits = BuiltPatchers.Open("packs", modlist).Traits;

        traits.Select(t => (t.Info.Name, t.Info.DisplayName)).ShouldBe(
        [
            ("HT_ArmorHelmetAlt", "Helmet Alt"),
            ("HT_ArmorHood", "Hood"),
            ("HT_DontManageThisItem", "Don't manage this item"),
            ("HT_IgnoreHeadgear", "Ignore Headgear"),
            ("HT_ApplyWorkaround", "Baldness workaround"),
            ("HT_EquipHeadgearHere", "Equip Headgear Here"),
            ("HT_UnequipHeadgearHere", "Unequip Headgear Here"),
        ]);
        traits.ShouldAllBe(t => t.Info.Category == "Helmet Toggle" && t.Info.Group == "HT" && t.Info.GroupName == "Helmet Toggle");
        traits.Where(t => t.AppliesTo(modlist.Context(hood))).Select(t => t.Info.Name).ShouldBe(["HT_ArmorHelmetAlt", "HT_ArmorHood", "HT_DontManageThisItem", "HT_IgnoreHeadgear"]);
        traits.Where(t => t.AppliesTo(modlist.Context(npc))).Select(t => t.Info.Name).ShouldBe(["HT_ApplyWorkaround"]);
    }

    [Fact]
    public void OffersEatingAnimationsFoodsAsOneChoiceEachAddingTheKeywordsItsScriptReadsAndTakingAnotherFoodsAway()
    {
        var eating = new Skyrim.SkyrimMod(ModKey.FromFileName("TaberuAnimation.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var patch = new Skyrim.SkyrimMod(ModKey.FromFileName("Patch.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var all = patch.Keywords.AddNew("EASKID_All");
        var breadGroup = patch.Keywords.AddNew("EASKID_Group02");
        var bread = patch.Keywords.AddNew("EASkey_Bread");
        var loaf = patch.Ingestibles.AddNew("Loaf");
        loaf.Keywords = [new FormLink<Skyrim.IKeywordGetter>(all.FormKey), new FormLink<Skyrim.IKeywordGetter>(breadGroup.FormKey), new FormLink<Skyrim.IKeywordGetter>(bread.FormKey)];
        var modlist = new TestModlist(GameRelease.SkyrimSE, eating, patch);
        var context = modlist.Context(loaf);

        var traits = BuiltPatchers.Open("packs", modlist).Traits;

        traits.Count.ShouldBe(98);
        traits.ShouldAllBe(t => t.Info.ExclusiveGroup == "EAS" && t.Info.Category == "Eating Animations and Sounds" && t.Info.Group == "EAS");
        traits.Single(t => t.Info.Name == "EASkey_Bread").IsPresent(context).ShouldBeTrue();
        var ale = traits.Single(t => t.Info.Name == "EASkey_Ale");
        ale.Info.DisplayName.ShouldBe("Ale");
        ale.IsPresent(context).ShouldBeFalse();
        ale.Expand(context).Select(e => e.Change).ShouldBe(
        [
            new RemoveKeyword(new KeywordForm(breadGroup.FormKey)),
            new RemoveKeyword(new KeywordForm(bread.FormKey)),
            new AddKeyword(new KeywordForm(all.FormKey)),
            new AddKeyword(new RuntimeKeyword("EASKID_Group01")),
            new AddKeyword(new RuntimeKeyword("EASkey_Ale")),
        ], ignoreOrder: true);
        traits.Single(t => t.Info.Name == "EASkey_Butter").Expand(context).Select(e => e.Change).ShouldBe(
        [
            new RemoveKeyword(new KeywordForm(bread.FormKey)),
            new AddKeyword(new KeywordForm(all.FormKey)),
            new AddKeyword(new KeywordForm(breadGroup.FormKey)),
            new AddKeyword(new RuntimeKeyword("EASkey_Butter")),
        ], ignoreOrder: true);
    }

    [Fact]
    public void OffersHarvestingPrayingAndIngredientAnimationsOnThePlantsShrinesAndIngredientsTheirScriptsRead()
    {
        var looting = new Skyrim.SkyrimMod(ModKey.FromFileName("LootingAnimations.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        looting.Keywords.AddNew("LA_Kneeled_Flower");
        var interactions = new Skyrim.SkyrimMod(ModKey.FromFileName("FirstPersonInteractions.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        interactions.Keywords.AddNew("FP_Shrine");
        var immersive = new Skyrim.SkyrimMod(ModKey.FromFileName("ImmersiveInteractions.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var root = immersive.Ingredients.AddNew("Nirnroot");
        var modlist = new TestModlist(GameRelease.SkyrimSE, looting, interactions, immersive);

        var traits = BuiltPatchers.Open("packs", modlist).Traits;

        traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category, t.Info.ExclusiveGroup)).ShouldBe(
        [
            ("LA_Kneeled_Flower", "Kneeled Flower", "Dynamic Looting and Harvesting", null),
            ("FP_Shrine", "Shrine", "First Person Interactions", null),
            ("FP_HarvestFirewood", "Harvest Firewood", "First Person Interactions", null),
            ("AR_IngredientBig", "Ingredient Big", "Immersive Interactions", "AR_Ingredient"),
            ("AR_IngredientBowl", "Ingredient Bowl", "Immersive Interactions", "AR_Ingredient"),
            ("AR_IngredientSmall", "Ingredient Small", "Immersive Interactions", "AR_Ingredient"),
        ]);
        traits.Where(t => t.AppliesTo(modlist.Context(root))).Select(t => t.Info.Name).ShouldBe(["AR_IngredientBig", "AR_IngredientBowl", "AR_IngredientSmall"]);
    }

    [Fact]
    public void OffersImmersiveAnimationFrameworksAnimationsOnFallout4IngestiblesNamedWithoutTheKeywordSuffix()
    {
        var iaf = new Fallout4.Fallout4Mod(ModKey.FromFileName("ImmersiveAnimationFramework.esp"), Fallout4.Fallout4Release.Fallout4);
        iaf.Keywords.AddNew("IAF_Nuka_Keyword");
        iaf.Keywords.AddNew("IAF_FakeChemKeyword");
        var cola = iaf.Ingestibles.AddNew("NukaCola");
        var other = new Fallout4.Fallout4Mod(ModKey.FromFileName("Other.esp"), Fallout4.Fallout4Release.Fallout4);
        other.Keywords.AddNew("IAF_Lookalike_Keyword");
        var modlist = new TestModlist(GameRelease.Fallout4, iaf, other);

        var traits = BuiltPatchers.Open("packs", modlist).Traits.Where(t => t.Info.Group == "IAF").ToList();

        traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category)).ShouldBe(
        [
            ("IAF_FakeChemKeyword", "Fake Chem", "Immersive Animation Framework"),
            ("IAF_Nuka_Keyword", "Nuka", "Immersive Animation Framework"),
        ]);
        traits.ShouldAllBe(t => t.AppliesTo(modlist.Context(cola)));
    }

    [Fact]
    public void LeavesDeviousDevicesOut()
    {
        var devices = new Fallout4.Fallout4Mod(ModKey.FromFileName("Devious Devices.esm"), Fallout4.Fallout4Release.Fallout4);
        devices.Keywords.AddNew("DD_kwCollar");

        BuiltPatchers.Open("packs", new TestModlist(GameRelease.Fallout4, devices)).Traits.ShouldBeEmpty();
    }

    [Fact]
    public void OffersOnlyTheKeywordThatWinsASharedEditorId()
    {
        var sexlab = new Skyrim.SkyrimMod(ModKey.FromFileName("SexLab.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        sexlab.Keywords.AddNew("SexLabNoStrip");
        var body = new Skyrim.SkyrimMod(ModKey.FromFileName("Body.esp"), Skyrim.SkyrimRelease.SkyrimSE);
        var copy = body.Keywords.AddNew("SexLabNoStrip");
        var armor = body.Armors.AddNew("Wig");
        var modlist = new TestModlist(GameRelease.SkyrimSE, sexlab, body);

        var trait = BuiltPatchers.Open("packs", modlist).Traits.ShouldHaveSingleItem();

        trait.Expand(modlist.Context(armor)).ShouldHaveSingleItem()
            .ShouldBe(new Contract.Edits.Edit(armor.FormKey, new Contract.Edits.AddKeyword(new Contract.Edits.KeywordForm(copy.FormKey))));
    }
}
