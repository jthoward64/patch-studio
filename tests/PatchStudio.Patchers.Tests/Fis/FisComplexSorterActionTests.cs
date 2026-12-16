// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisComplexSorterActionTests
{
    private const string EcoFile = "Complex Sorter/Plugins/ECO_Patcher.ini";
    private const string EcoType = "fis:eco";
    private const string EntryPoint = "packs:ECO_EntryPoint";
    private const string EcoReason = "Complex Sorter rule in Complex Sorter/Plugins/ECO_Patcher.ini";

    // ECO_Patcher.ini as ECO ships it, its settings and its armor, weapon and recipe sections
    private const string EcoPatcher = """
        [Plugin]
        id = cpp_ecoPatcher
        name = ECO Patcher
        desc = Equipment and Crafting Overhaul (ECO) Patcher
        type = pluginRecordModifier
        activeDefault = true
        requiredFiles = Dank_ECO.esp
        task = EcoPatcher:Patch records for ECO
        [Settings]
        descArmoWeap = form:text:"-= ARMOUR =-"
        bArmourEntry = setting:bool:true:"Add Entry Point Keyword"
        bArmourEntry:hint = "Apply the keyword to all items globally instead of having to apply it to each instance of an item individually in game."
        bArmourINNR = setting:bool:true:"Add missing INNR"
        bWeaponEntry = setting:bool:true:"Add Entry Point Keyword"
        bWeaponINNR = setting:bool:true:"Add missing INNR"
        bMoveRecipe = setting:bool:true:"Enable Crafting Recipe Processing"
        bNoVanillaItems = setting:bool:true:"Ignore Vanilla Items"
        bFromChemistryStationOnly = setting:bool:true:"Only move recipes from Chem Station"
        bAmmo = setting:bool:true:"Move Ammo recipes to Ammo Station"
        bAlch = setting:bool:false:"Move ALCH (aid,food,...) recipes to Utility Station"
        [Rules.ARMO.prefilter.beforeMain]
        not $bArmourEntry, not $bArmourINNR = IGNORE
        SPECIAL:MasterESP equals AutoUnequipPipboy = IGNORE
        "Record Header\Record Flags\Non-Playable" equals 1 = IGNORE
        not FULL exists = IGNORE
        not SPECIAL:recordHasHumanRace = IGNORE
        $bArmourEntry, not KEYWORDS contains ECO_HasEntryPoint = KEEP
        $bArmourEntry, not APPR hasKeyword ap_any_ECO_EE = KEEP
        $bArmourINNR, not INRD exists = KEEP
        $bArmourINNR, INRD:link:EDID equals "" = KEEP
        [Rules.ARMO.beforeMain]
        $bArmourEntry, not KEYWORDS contains ECO_HasEntryPoint = SPECIAL:AddKeyword:KEYWORDS:ECO_HasEntryPoint
        $bArmourEntry, not APPR hasKeyword ap_any_ECO_EE = SPECIAL:AddKeyword:APPR:ap_any_ECO_EE
        $bArmourINNR, not KEYWORDS contains ArmorTypePower, not INRD exists = SPECIAL:SetFieldRecRef:INRD:INNR:dn_CommonArmor
        $bArmourINNR, not KEYWORDS contains ArmorTypePower, INRD:link:EDID equals "" = SPECIAL:SetFieldRecRef:INRD:INNR:dn_CommonArmor
        $bArmourINNR, KEYWORDS contains ArmorTypePower, not INRD exists = SPECIAL:SetFieldRecRef:INRD:INNR:dn_PowerArmor
        $bArmourINNR, KEYWORDS contains ArmorTypePower, INRD:link:EDID equals "" = SPECIAL:SetFieldRecRef:INRD:INNR:dn_PowerArmor
        $bArmourINNR, INRD exists, not INRD:link:EDID equals "", "OBTE\OBTE - Count" numEquals 0 = SPECIAL:RecordScript:AddNode OBTE(AddEntryAt 1(FindNode OBTS))
        [Rules.COBJ.prefilter.beforeMain]
        not $bMoveRecipe = IGNORE
        $bNoVanillaItems, SPECIAL:MasterESP equals Fallout4|DLCRobot|DLCworkshop01|DLCCoast|DLCworkshop02|DLCworkshop03|DLCNukaWorld = IGNORE
        not BNAM exists = IGNORE
        not CNAM exists = IGNORE
        $bFromChemistryStationOnly, not BNAM contains "WorkbenchChemlab" = IGNORE
        $bAmmo, CNAM:link:"Record Header\Signature" equals AMMO = KEEP
        CNAM:link:"Record Header\Signature" equals ALCH, "FNAM\[0]" endsWith "[KYWD:00102150]" = IGNORE
        $bAlch, CNAM:link:"Record Header\Signature" equals ALCH = KEEP
        [Rules.COBJ.beforeMain]
        $bAmmo, CNAM:link:"Record Header\Signature" equals AMMO = SPECIAL:SetFieldRecRef:BNAM:KYWD:ECO_BenchModes_Ammo
        $bAlch, CNAM:link:"Record Header\Signature" equals ALCH = SPECIAL:SetFieldRecRef:BNAM:KYWD:ECO_BenchModes_Utility
        [Rules.WEAP.prefilter.beforeMain]
        not $bWeaponEntry, not $bWeaponINNR = IGNORE
        "Record Header\Record Flags\Non-Playable" equals 1 = IGNORE
        not FULL exists = IGNORE
        not KWDA exists = IGNORE
        not "ETYP - Equipment Type:link:EDID" equals BothHands|BothHandsLeftOptional|RightHand = IGNORE
        "DNAM - Data\Flags" hasFlag "Not Used In Normal Combat|Non Hostile|Can't Drop|Embedded Weapon|Not Playable" = IGNORE
        $bWeaponEntry, not KEYWORDS contains ECO_HasEntryPoint = KEEP
        $bWeaponEntry, not APPR hasKeyword ap_any_ECO_EE = KEEP
        $bWeaponINNR, not INRD exists = KEEP
        $bWeaponINNR, INRD:link:EDID equals "" = KEEP
        [Rules.WEAP.beforeMain]
        $bWeaponEntry, not KEYWORDS contains ECO_HasEntryPoint = SPECIAL:AddKeyword:KEYWORDS:ECO_HasEntryPoint
        $bWeaponEntry, not APPR hasKeyword ap_any_ECO_EE = SPECIAL:AddKeyword:APPR:ap_any_ECO_EE
        $bWeaponINNR, "DNAM - Data\Animation Type" equals Gun, not INRD exists = SPECIAL:SetFieldRecRef:INRD:INNR:dn_CommonGun
        $bWeaponINNR, "DNAM - Data\Animation Type" equals Gun, INRD:link:EDID equals "" = SPECIAL:SetFieldRecRef:INRD:INNR:dn_CommonGun
        """;

    private readonly Fallout4Mod _game = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
    private readonly Fallout4Mod _eco = new(ModKey.FromFileName("Dank_ECO.esp"), Fallout4Release.Fallout4);
    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
    private readonly Race _human;
    private readonly EquipType _bothHands;
    private readonly Keyword _chemlab;

    public FisComplexSorterActionTests()
    {
        _human = new Race(new FormKey(_game.ModKey, 0x13746), Fallout4Release.Fallout4) { EditorID = "HumanRace" };
        _game.Races.Add(_human);
        _chemlab = new Keyword(new FormKey(_game.ModKey, 0x102150), Fallout4Release.Fallout4) { EditorID = "WorkbenchChemlab" };
        _game.Keywords.Add(_chemlab);
        _bothHands = _game.EquipTypes.AddNew("BothHands");
        _game.InstanceNamingRules.AddNew("dn_CommonArmor");
        _game.InstanceNamingRules.AddNew("dn_CommonGun");
        _game.Keywords.AddNew("ArmorTypePower");
        foreach (var keyword in new[] { "ECO_HasEntryPoint", "ap_any_ECO_EE", "ECO_BenchModes_Ammo", "ECO_BenchModes_Utility" })
        {
            _eco.Keywords.AddNew(keyword);
        }
    }

    [Fact]
    public void EcosRunGivesAPlainArmorItsEntryPointKeywordSlotAndNamingRuleUnlessASettingTurnsThemOff()
    {
        var suit = Suit("Gear_Suit");
        var modlist = Modlist();
        var eco = Eco(modlist);

        Suggested(eco, modlist, suit).ShouldBe([new Suggestion(EntryPoint, EcoReason), new Suggestion("fis:ComplexSorter.InstanceNamingRule.dn_CommonArmor", EcoReason)]);
        Suggested(eco, modlist, suit, ("eco-armor-entry", false)).Select(s => s.Trait).ShouldBe(["fis:ComplexSorter.InstanceNamingRule.dn_CommonArmor"]);
        Suggested(eco, modlist, suit, ("eco-armor-entry", false), ("eco-armor-naming", false)).ShouldBeEmpty();
        Suggested(eco, modlist, suit, ("eco-weapon-entry", false), ("eco-weapon-naming", false)).Count.ShouldBe(2);
        eco.Suggest(modlist.Context(suit), RecipeAsk.Shown(modlist)).ShouldBeEmpty();
        eco.Suggest(modlist.Context(suit), RecipeAsks.Run(EntryPoint)).Select(s => s.Trait).ShouldNotContain(EntryPoint);
    }

    [Fact]
    public void EcosTypeCoversItsArmorAndWeaponSectionsWithOurSettingsDefaultingToTheUsersAndKeywordPacksEntryPoint()
    {
        var modlist = Modlist();
        modlist.EditScripts["M8r Complex Item Sorter/Rules (User)/settings.ini"] = "[Settings]\nplugin.cpp_ecoPatcher.bArmourINNR=0\n";
        var session = BuiltPatchers.Get("fis").Open(modlist, new FakeLogger()).Session.ShouldNotBeNull();
        var eco = session.Recipes.Single(r => r.Type?.Id == EcoType);

        (eco.Type!.DisplayName, eco.Info.DisplayName).ShouldBe(("ECO Armor and Weapons", "ECO entry points and naming rules"));
        eco.RecordTypes.ShouldBe(["Armor", "Weapon"], ignoreOrder: true);
        eco.Traits.ShouldBe(
            [EntryPoint, "fis:ComplexSorter.InstanceNamingRule.dn_CommonArmor", "fis:ComplexSorter.InstanceNamingRule.dn_PowerArmor", "fis:ComplexSorter.InstanceNamingRule.dn_CommonGun"],
            ignoreOrder: true);
        eco.Settings.Cast<ToggleSetting>().Select(t => (t.Id, t.Default)).ShouldBe(
            [("eco-armor-entry", true), ("eco-armor-naming", false), ("eco-weapon-entry", true), ("eco-weapon-naming", true)]);
        eco.Settings[0].Description.ShouldBe("The keyword and attach parent slot that ECO's equipment mods attach to");
        session.Recipes.ShouldNotContain(r => r.Type!.Id.StartsWith("fis:cs:", StringComparison.Ordinal));
        session.Traits.ShouldNotContain(t => t.Info.Name == "ComplexSorter.Keyword.ECO_HasEntryPoint" || t.Info.Name == "ComplexSorter.AttachParentSlot.ap_any_ECO_EE");
        BuiltPatchers.Open("packs", modlist).Traits.ShouldContain(t => $"packs:{t.Info.Name}" == EntryPoint);
        session.Recipes.Single(r => r.Type?.Id == RecipeType.ItemSorting).Traits.ShouldNotContain(t => t.Contains("ComplexSorter", StringComparison.Ordinal));
    }

    [Fact]
    public void AnArmorEcoAlreadyServesOrThePrefiltersLeaveOutGetsNothing()
    {
        var served = Suit("Gear_Served");
        served.Keywords = [_eco.Keywords.Single(k => k.EditorID == "ECO_HasEntryPoint").ToLink()];
        served.AttachParentSlots = [_eco.Keywords.Single(k => k.EditorID == "ap_any_ECO_EE").ToLink()];
        served.InstanceNaming.SetTo(_game.InstanceNamingRules.First(r => r.EditorID == "dn_CommonArmor"));
        var hidden = Suit("Gear_Hidden");
        hidden.MajorFlags = Armor.MajorFlag.NonPlayable;
        var mutant = Suit("Gear_Mutant");
        mutant.Race.SetTo(_mod.Races.AddNew("SuperMutantRace"));
        var modlist = Modlist();
        var eco = Eco(modlist);

        Suggested(eco, modlist, served).ShouldBeEmpty();
        Suggested(eco, modlist, hidden).ShouldBeEmpty();
        Suggested(eco, modlist, mutant).ShouldBeEmpty();
    }

    [Fact]
    public void EcosRunGivesAGunItsEntryPointAndTheCommonGunNamingRule()
    {
        var gun = _mod.Weapons.AddNew("Gear_Gun");
        gun.Name = "Gun";
        gun.AnimationType = Weapon.AnimationTypes.Gun;
        gun.EquipmentType.SetTo(_bothHands);
        gun.Keywords = [_mod.Keywords.AddNew("WeaponTypeRifle").ToLink()];
        var modlist = Modlist();

        Suggested(Eco(modlist), modlist, gun).Select(s => s.Trait).ShouldBe(
            [EntryPoint, "fis:ComplexSorter.InstanceNamingRule.dn_CommonGun"]);
    }

    [Fact]
    public void MovingRecipesToEcosWorkbenchesMovesAModsAmmoRecipeFromTheChemStationAndAnAidOrGameRecipeOnlyWhenItsSettingSaysSo()
    {
        var ammo = _mod.Ammunitions.AddNew("Gear_Ammo");
        var stim = _mod.Ingestibles.AddNew("Gear_Stim");
        var ammoRecipe = Recipe("co_Ammo", ammo);
        var stimRecipe = Recipe("co_Stim", stim);
        var vanilla = _game.ConstructibleObjects.AddNew("co_Vanilla");
        vanilla.CreatedObject.SetTo(ammo);
        vanilla.WorkbenchKeyword.SetTo(_chemlab);
        var modlist = Modlist();
        var move = BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == RecipeType.MoveRecipes);

        (move.Type!.DisplayName, move.Info.Description).ShouldBe(("Move Recipes to Workbenches", "Crafting recipes moved from the Chem Station to Equipment and Crafting Overhaul's workbenches"));
        Choice(move).ShouldBe(("move-target", "Workbenches", "eco", "Whose workbenches the recipes move to", "eco=Equipment and Crafting Overhaul"));
        move.Settings.Select(t => t.Id).ShouldBe(
            ["move-target", "move-ammo", "move-armor", "move-weapons", "move-explosives", "move-aid", "move-misc", "move-notes", "move-ignore-vanilla", "move-chem-only"]);
        move.RecordTypes.ShouldBe(["ConstructibleObject"]);
        Suggested(move, modlist, ammoRecipe).ShouldBe([new Suggestion("fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo", EcoReason)]);
        Suggested(move, modlist, ammoRecipe, ("move-ammo", false)).ShouldBeEmpty();
        Suggested(move, modlist, stimRecipe).ShouldBeEmpty();
        Suggested(move, modlist, stimRecipe, ("move-aid", true)).Select(s => s.Trait).ShouldBe(["fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Utility"]);
        Suggested(move, modlist, vanilla).ShouldBeEmpty();
        Suggested(move, modlist, vanilla, ("move-ignore-vanilla", false)).Select(s => s.Trait).ShouldBe(["fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo"]);
    }

    [Fact]
    public void EcoReadsAnArmorAsEarlierLayersLeaveItsKeywordsSlotsAndNamingRule()
    {
        var suit = Suit("Gear_Suit");
        _game.InstanceNamingRules.AddNew("dn_PowerArmor");
        var modlist = Modlist();
        var eco = Eco(modlist);
        var entryPoint = new AddKeyword(new KeywordForm(_eco.Keywords.Single(k => k.EditorID == "ECO_HasEntryPoint").FormKey));
        var slot = new AddAttachParentSlot(_eco.Keywords.Single(k => k.EditorID == "ap_any_ECO_EE").FormKey);
        var power = new AddKeyword(new KeywordForm(_game.Keywords.Single(k => k.EditorID == "ArmorTypePower").FormKey));
        var named = new SetLink(RecordLink.InstanceNamingRule, _game.InstanceNamingRules.Single(r => r.EditorID == "dn_CommonArmor").FormKey);

        Traits(eco, modlist, suit, entryPoint, slot).ShouldBe(["fis:ComplexSorter.InstanceNamingRule.dn_CommonArmor"]);
        Traits(eco, modlist, suit, power).ShouldBe([EntryPoint, "fis:ComplexSorter.InstanceNamingRule.dn_PowerArmor"]);
        Traits(eco, modlist, suit, entryPoint, slot, named).ShouldBeEmpty();
    }

    [Fact]
    public void MovingRecipesLeavesARecipeAnEarlierLayerMovedOffTheChemStation()
    {
        var ammoRecipe = Recipe("co_Ammo", _mod.Ammunitions.AddNew("Gear_Ammo"));
        var bench = _game.Keywords.AddNew("WorkbenchWeaponsA");
        var modlist = Modlist();
        var move = BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == RecipeType.MoveRecipes);

        Traits(move, modlist, ammoRecipe).ShouldBe(["fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo"]);
        Traits(move, modlist, ammoRecipe, new SetLink(RecordLink.WorkbenchKeyword, bench.FormKey)).ShouldBeEmpty();
    }

    [Fact]
    public void MovingRecipesReadsARecipesCategoriesAsEarlierLayersLeaveThem()
    {
        var food = _mod.Keywords.AddNew("RecipeFood");
        var stimRecipe = Recipe("co_Stim", _mod.Ingestibles.AddNew("Gear_Stim"));
        stimRecipe.Categories = [food.ToLink()];
        var modlist = Modlist();
        var move = BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == RecipeType.MoveRecipes);

        Traits(move, modlist, stimRecipe, [("move-aid", true)]).ShouldBe(["fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Utility"]);
        Traits(move, modlist, stimRecipe, [("move-aid", true)], new ReplaceLinks(food.FormKey, _chemlab.FormKey)).ShouldBeEmpty();
    }

    [Fact]
    public void TheSessionExpandsEveryActionTraitAppliedToARecordAsItsOwnEditsAre()
    {
        var suit = Suit("Gear_Suit");
        var ammo = _mod.Ammunitions.AddNew("Gear_Ammo");
        var recipe = Recipe("co_Ammo", ammo);
        var modlist = Modlist();
        var session = BuiltPatchers.Get("fis").Open(modlist, new FakeLogger()).Session.ShouldNotBeNull();
        ITrait Trait(string name) => session.Traits.Single(t => t.Info.Name == name);
        var bench = Trait("ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo");
        var naming = Trait("ComplexSorter.InstanceNamingRule.dn_CommonArmor");

        session.Expand(modlist.Context(recipe), [bench]).Select(e => (e.Trait, e.Edit)).ShouldBe([(bench, bench.Expand(modlist.Context(recipe)).Single())]);
        session.Expand(modlist.Context(suit), [naming]).Select(e => (e.Trait, e.Edit)).ShouldBe([(naming, naming.Expand(modlist.Context(suit)).Single())]);
    }

    [Fact]
    public void EachChangeIsATraitOfItsPluginWhoseEditsMakeItAndOneWhoseTargetTheLoadOrderLacksAppliesToNothing()
    {
        var suit = Suit("Gear_Suit");
        var power = Suit("Gear_Power");
        power.Keywords = [_game.Keywords.Single(k => k.EditorID == "ArmorTypePower").ToLink()];
        var ammo = _mod.Ammunitions.AddNew("Gear_Ammo");
        var recipe = Recipe("co_Ammo", ammo);
        var modlist = Modlist();
        var log = new FakeLogger();
        var session = BuiltPatchers.Get("fis").Open(modlist, log).Session.ShouldNotBeNull();
        ITrait Trait(string name) => session.Traits.Single(t => t.Info.Name == name);
        var naming = Trait("ComplexSorter.InstanceNamingRule.dn_CommonArmor");
        var bench = Trait("ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo");
        var missing = Trait("ComplexSorter.InstanceNamingRule.dn_PowerArmor");

        naming.Info.Category.ShouldBe("ECO Patcher");
        naming.Expand(modlist.Context(suit)).ShouldBe([new Edit(suit.FormKey, new SetLink(RecordLink.InstanceNamingRule, _game.InstanceNamingRules.Single(r => r.EditorID == "dn_CommonArmor").FormKey))]);
        bench.Expand(modlist.Context(recipe)).ShouldBe([new Edit(recipe.FormKey, new SetLink(RecordLink.WorkbenchKeyword, _eco.Keywords.Single(k => k.EditorID == "ECO_BenchModes_Ammo").FormKey))]);
        (bench.AppliesTo(modlist.Context(recipe)), bench.AppliesTo(modlist.Context(suit)), naming.AppliesTo(modlist.Context(suit))).ShouldBe((true, false, true));
        (missing.AppliesTo(modlist.Context(power)), missing.Expand(modlist.Context(power)).Any()).ShouldBe((false, false));
        Suggested(session.Recipes.Single(r => r.Type?.Id == EcoType), modlist, power).Select(s => s.Trait).ShouldBe([EntryPoint]);
        session.Layout.ShouldBeOfType<TraitSection>().Children.OfType<TraitCheckboxes>().Single(c => c.Name == "ECO Patcher").Traits.ShouldBe(
        [
            "ComplexSorter.InstanceNamingRule.dn_CommonArmor",
            "ComplexSorter.InstanceNamingRule.dn_PowerArmor", "ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo", "ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Utility",
            "ComplexSorter.InstanceNamingRule.dn_CommonGun",
        ]);
        // the RecordScript rule is not applied
        log.Lines.ShouldHaveSingleItem().ShouldContain("Left out 1 Complex Sorter rules", Case.Sensitive);
    }

    [Fact]
    public void AnimationsRunAngelsRulesOffByDefaultAddingAnimationKeywordsAfterTheTagIsFoundAndEndingItsSet()
    {
        var iaf = new Fallout4Mod(ModKey.FromFileName("ImmersiveAnimationFramework.esp"), Fallout4Release.Fallout4);
        foreach (var keyword in new[] { "IAF_EatSoupBowl_Keyword", "IAF_EatRandomBowl_Keyword", "IAF_EatGeneric_Keyword", "HC_SustenanceType_QuenchesThirst" })
        {
            iaf.Keywords.AddNew(keyword);
        }
        var stew = Food("Gear_Stew");
        var bowl = Food("Gear_SoupBowl");
        var bread = Food("Gear_Bread");
        var animated = Food("Gear_AnimatedStew");
        animated.Keywords = [iaf.Keywords.Single(k => k.EditorID == "IAF_EatSoupBowl_Keyword").ToLink()];
        var modlist = new TestModlist(GameRelease.Fallout4, _game, iaf, _mod);
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] =
            """<TagConfiguration><tags iconLibraryFile="Lib.swf"><tag keyword="Soup" icon="I.Soup" /><tag keyword="Food" icon="I.Food" /></tags></TagConfiguration>""";
        // a stand-in for the tagging that comes first, on by default
        modlist.Files["Complex Sorter/Plugins/Tagger.ini"] = "[Plugin]\nid = tagger\nactiveDefault = true\nuseTagSet = FIS\n[Rules.ALCH]\nEDID contains Stew = food_soup\n* = food\n[TagSet.FIS]\nfood_soup=[Soup]\nfood=[Food]\n";
        // Angel's ALCH Enhancements and IAF as it ships, off by default, with some of its after-match lines
        modlist.Files["Complex Sorter/Plugins/Angel_ALCHEnhancements+IAF.ini"] = """
            [Plugin]
            id = AngelALCHEnhandIAF
            name = Angel's ALCH Enhancements and IAF
            desc = Enhancements for ALCH Tagging, including adding keywords for survival players and also IAF animations
            type = pluginRecordModifier
            activeDefault = false
            requiredRecordTypes = ALCH
            task = ItemSorterTags:Item sorter tags
            defaultRulesPriority = main
            useTagSet = FIS
            [Settings]
            bFood = setting:bool:true:"Add animations to eatables"
            [Rules.ALCH.afterMatch]
            TagIdent equals "Device|Settings"=SPECIAL:AddKeyword:HC_IgnoreAsFood, SPECIAL: EndRuleset
            KEYWORDS contains IAF_EatSoupBowl_Keyword|IAF_EatGeneric_Keyword = SPECIAL:EndRuleset
            $bFood,SPECIAL:TagIdent equals food_soup = SPECIAL:AddKeyword:IAF_EatSoupBowl_Keyword, SPECIAL:AddKeyword:HC_SustenanceType_QuenchesThirst, SPECIAL:EndRuleset
            $bFood,SPECIAL:TagIdent equals food|radfood, EDID contains SoupBowl = SPECIAL:AddKeyword:IAF_EatSoupBowl_Keyword, SPECIAL:EndRuleset
            $bFood,SPECIAL:TagIdent equals food|radfood, EDID contains Bowl|Soup, not EDID contains NoodleBowl|SoupBowl|StewBowl = SPECIAL:AddKeyword:IAF_EatRandomBowl_Keyword, SPECIAL:EndRuleset
            $bFood,SPECIAL:TagIdent equals food|radfood = SPECIAL:AddKeyword:IAF_EatGeneric_Keyword, SPECIAL:EndRuleset
            """;
        var recipes = BuiltPatchers.Open("fis", modlist).Recipes;
        var angel = recipes.Single(r => r.Type?.Id == "fis:animations");
        List<string> Run(Ingestible food, params (string, object)[] settings) =>
            [.. angel.Suggest(modlist.Context(food), RecipeAsks.Run(modlist) with { Settings = settings.ToDictionary(s => s.Item1, s => s.Item2) }).Select(s => s.Trait)];

        Run(stew).ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatSoupBowl_Keyword", "fis:ComplexSorter.Keyword.HC_SustenanceType_QuenchesThirst"]);
        Run(bowl).ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatSoupBowl_Keyword"]);
        Run(bread).ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatGeneric_Keyword"]);
        Run(bread, ("animate-food", false)).ShouldBeEmpty();
        Run(animated).ShouldBeEmpty();
        Choice(angel).ShouldBe(("animation-rules", "Rules", "AngelALCHEnhandIAF", "Which Complex Sorter plugin's rules choose the animations",
            "AngelALCHEnhandIAF=Angel's ALCH Enhancements and IAF"));
        angel.Settings.OfType<ToggleSetting>().Select(t => (t.Id, t.Default)).ShouldBe(
            [("animate-food", true), ("animate-drink", false), ("animate-aid", false), ("animate-chems", false), ("animate-vanilla", false)]);
        recipes.ShouldNotContain(r => r.Type!.Id == "fis:cs:AngelALCHEnhandIAF");
        recipes.Single(r => r.Type?.Id == RecipeType.ItemSorting).Suggest(modlist.Context(stew), RecipeAsk.Shown(modlist)).Single().Trait.ShouldBe("fis:Soup");
        recipes.ShouldNotContain(r => r.Type!.Id == "fis:cs:tagger");
        DeclaredTypes.ShouldCover(BuiltPatchers.Open("fis", modlist).Traits.Single(t => t.Info.Name == "ComplexSorter.Keyword.IAF_EatSoupBowl_Keyword"), modlist, _game, iaf, _mod);
    }

    [Fact]
    public void MovingRecipesOffersAwkcrsWorkbenchesWhereItIsLoadedLeavingTheGamesOwnAloneUnlessToldAndDefaultsToWhatTheUserMovesWith()
    {
        var awkcr = new Fallout4Mod(ModKey.FromFileName("ArmorKeywords.esm"), Fallout4Release.Fallout4);
        foreach (var keyword in new[] { "AEC_ck_AmmunitionCraftingKey", "AEC_ck_ArmorsmithCraftingKey", "AEC_ck_ExplosivesCraftingKey", "AEC_ck_WeaponsmithCraftingKey" })
        {
            awkcr.Keywords.AddNew(keyword);
        }
        var ammo = _mod.Ammunitions.AddNew("Gear_Ammo");
        var ammoRecipe = Recipe("co_Ammo", ammo);
        var vanilla = _game.ConstructibleObjects.AddNew("co_Vanilla");
        vanilla.CreatedObject.SetTo(ammo);
        vanilla.WorkbenchKeyword.SetTo(_chemlab);
        TestModlist Loaded(params Fallout4Mod[] mods)
        {
            var modlist = new TestModlist(GameRelease.Fallout4, [_game, .. mods, _mod]);
            modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] = """<TagConfiguration><tags iconLibraryFile="Lib.swf"></tags></TagConfiguration>""";
            // Complex Sorter's own plugin for AWKCR's workbenches as it ships
            modlist.EditScripts["M8r Complex Item Sorter/Plugins/AWKCR Workbenches.ini"] = """
                [Plugin]
                id = cpp_awkcrWorkbenches
                name = AWKCR Workbenches
                type = pluginRecordModifier
                activeDefault = false
                requiredFiles = ArmorKeywords.esm
                requiredRecordTypes = COBJ
                task = RecipesMover:Move recipes to other stations
                [Settings]
                bAmmo = setting:bool:true:"Move ammo recipes to ammunition workbench"
                bArmo = setting:bool:true:"Move armor recipes to armorsmith workbench"
                bExpl = setting:bool:true:"Move explosive recipes to explosives workbench"
                bWeap = setting:bool:true:"Move weapon recipes to weaponsmith workbench"
                [Rules.COBJ.prefilter]
                BNAM exists, CNAM exists, BNAM contains "WorkbenchChemlab",CNAM:link:"Record Header\Signature" equals AMMO|ARMO|WEAP = KEEP
                [Rules.COBJ]
                $bAmmo,CNAM:link:"Record Header\Signature" equals AMMO = SPECIAL:SetFieldRecRef:BNAM:KYWD:AEC_ck_AmmunitionCraftingKey
                $bArmo,CNAM:link:"Record Header\Signature" equals ARMO = SPECIAL:SetFieldRecRef:BNAM:KYWD:AEC_ck_ArmorsmithCraftingKey
                """;
            if (mods.Contains(_eco))
            {
                modlist.Files[EcoFile] = EcoPatcher;
            }
            return modlist;
        }
        var both = Loaded(_eco, awkcr);
        var move = BuiltPatchers.Open("fis", both).Recipes.Single(r => r.Type?.Id == RecipeType.MoveRecipes);
        const string Reason = "Complex Sorter rule in M8r Complex Item Sorter/Plugins/AWKCR Workbenches.ini";

        Choice(move).ShouldBe(("move-target", "Workbenches", "eco", "Whose workbenches the recipes move to",
            "eco=Equipment and Crafting Overhaul|awkcr=Armor and Weapon Keywords Community Resource"));
        move.Info.Description.ShouldBe("Crafting recipes moved from the Chem Station to the workbenches of Equipment and Crafting Overhaul or of the Armor and Weapon Keywords Community Resource");
        move.Traits.ShouldContain("fis:ComplexSorter.WorkbenchKeyword.AEC_ck_AmmunitionCraftingKey");
        Suggested(move, both, ammoRecipe).Select(s => s.Trait).ShouldBe(["fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo"]);
        Suggested(move, both, ammoRecipe, ("move-target", "awkcr")).ShouldBe([new Suggestion("fis:ComplexSorter.WorkbenchKeyword.AEC_ck_AmmunitionCraftingKey", Reason)]);
        Suggested(move, both, ammoRecipe, ("move-target", "awkcr"), ("move-ammo", false)).ShouldBeEmpty();
        Suggested(move, both, vanilla, ("move-target", "awkcr")).ShouldBeEmpty();
        Suggested(move, both, vanilla, ("move-target", "awkcr"), ("move-ignore-vanilla", false)).Select(s => s.Trait).ShouldBe(["fis:ComplexSorter.WorkbenchKeyword.AEC_ck_AmmunitionCraftingKey"]);
        BuiltPatchers.Open("fis", both).Recipes.ShouldNotContain(r => r.Type!.Id.StartsWith("fis:cs:", StringComparison.Ordinal));

        var alone = Loaded(awkcr);
        var awkcrOnly = BuiltPatchers.Open("fis", alone).Recipes.Single(r => r.Type?.Id == RecipeType.MoveRecipes);
        Choice(awkcrOnly).Item5.ShouldBe("awkcr=Armor and Weapon Keywords Community Resource");
        awkcrOnly.Info.Description.ShouldBe("Crafting recipes moved from the Chem Station to the workbenches of the Armor and Weapon Keywords Community Resource");
        Suggested(awkcrOnly, alone, ammoRecipe).Select(s => s.Trait).ShouldBe(["fis:ComplexSorter.WorkbenchKeyword.AEC_ck_AmmunitionCraftingKey"]);

        both.EditScripts["M8r Complex Item Sorter/Rules (User)/settings.ini"] = "[Settings]\nplugin.cpp_awkcrWorkbenches.active=1\nplugin.cpp_ecoPatcher.bMoveRecipe=0\n";
        Choice(BuiltPatchers.Open("fis", both).Recipes.Single(r => r.Type?.Id == RecipeType.MoveRecipes)).Item3.ShouldBe("awkcr");
        BuiltPatchers.Open("fis", Modlist()).Recipes.Count(r => r.Type?.Id == RecipeType.MoveRecipes).ShouldBe(1);
        BuiltPatchers.Open("fis", Loaded()).Recipes.ShouldNotContain(r => r.Type!.Id == RecipeType.MoveRecipes);
    }

    [Fact]
    public void AnimationsDefaultToComplexSortersOwnIafRulesByTheFoundTagLeavingTheGamesOwnAloneUnlessToldAndCanUseAngelsInstead()
    {
        var iaf = new Fallout4Mod(ModKey.FromFileName("ImmersiveAnimationFramework.esp"), Fallout4Release.Fallout4);
        foreach (var keyword in new[] { "IAF_EatGeneric_Keyword", "IAF_EatSoupBowl_Keyword", "IAF_EatStewBowl_Keyword" })
        {
            iaf.Keywords.AddNew(keyword);
        }
        var stew = Food("Gear_Stew");
        var bread = Food("Gear_Bread");
        var apple = _game.Ingestibles.AddNew("Apple");
        apple.Name = "Apple";
        var modlist = new TestModlist(GameRelease.Fallout4, _game, iaf, _mod);
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] =
            """<TagConfiguration><tags iconLibraryFile="Lib.swf"><tag keyword="Soup" icon="I.Soup" /><tag keyword="Food" icon="I.Food" /></tags></TagConfiguration>""";
        modlist.Files["Complex Sorter/Plugins/Tagger.ini"] = "[Plugin]\nid = tagger\nactiveDefault = true\nuseTagSet = FIS\n[Rules.ALCH]\nEDID contains Stew = food_stew\n* = food\n[TagSet.FIS]\nfood_stew=[Soup]\nfood=[Food]\n";
        // Complex Sorter's own plugin for the framework, with some of its lines
        modlist.EditScripts["M8r Complex Item Sorter/Plugins/Immersive Animation Framework Patcher.ini"] = """
            [Plugin]
            id = cpp_immAniFwPatcher
            name = Immersive Animation Fr. Patcher
            type = pluginRecordModifier
            activeDefault = false
            requiredFiles = ImmersiveAnimationFramework.esp
            requiredRecordTypes = ALCH
            requiredPlugins = cpp_itemSorterTags
            [Settings]
            bFood = setting:bool:true:"Add animations to eatables"
            bDrink = setting:bool:true:"Add animations to drinkables"
            bAids = setting:bool:true:"Add animations to aids"
            bChems = setting:bool:true:"Add animations to chems"
            bVanilla = setting:bool:false:"Process vanilla mod files"
            [Rules.ALCH.afterMatch]
            not $bVanilla, SPECIAL:MasterESP equals Fallout4|DLCRobot|DLCworkshop01|DLCCoast|DLCworkshop02|DLCworkshop03|DLCNukaWorld = SPECIAL:EndRuleset
            SPECIAL:MasterESP equals ImmersiveAnimationFramework = SPECIAL:EndRuleset
            $bFood,SPECIAL:TagIdent equals food_stew                                            = SPECIAL:AddKeyword:IAF_EatStewBowl_Keyword, SPECIAL:EndRuleset
            $bFood,SPECIAL:TagIdent equals food|radfood                                         = SPECIAL:AddKeyword:IAF_EatGeneric_Keyword,       SPECIAL:EndRuleset
            """;
        modlist.Files["Complex Sorter/Plugins/Angel_ALCHEnhancements+IAF.ini"] = """
            [Plugin]
            id = AngelALCHEnhandIAF
            name = Angel's ALCH Enhancements and IAF
            activeDefault = false
            task = ItemSorterTags:Item sorter tags
            [Settings]
            bFood = setting:bool:true:"Add animations to eatables"
            [Rules.ALCH.afterMatch]
            $bFood,SPECIAL:TagIdent equals food_stew = SPECIAL:AddKeyword:IAF_EatSoupBowl_Keyword, SPECIAL:EndRuleset
            """;
        var animations = BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == "fis:animations");
        List<string> Run(Ingestible food, params (string, object)[] settings) =>
            [.. animations.Suggest(modlist.Context(food), RecipeAsks.Run(modlist) with { Settings = settings.ToDictionary(s => s.Item1, s => s.Item2) }).Select(s => s.Trait)];

        (animations.Type!.DisplayName, animations.RecordTypes.Single()).ShouldBe(("Animations", "Ingestible"));
        Choice(animations).ShouldBe(("animation-rules", "Rules", "cpp_immAniFwPatcher", "Which Complex Sorter plugin's rules choose the animations",
            "cpp_immAniFwPatcher=Immersive Animation Fr. Patcher|AngelALCHEnhandIAF=Angel's ALCH Enhancements and IAF"));
        animations.Settings.OfType<ToggleSetting>().Select(t => (t.Id, t.Default)).ShouldBe(
            [("animate-food", true), ("animate-drink", true), ("animate-aid", true), ("animate-chems", true), ("animate-vanilla", false)]);
        Run(stew).ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatStewBowl_Keyword"]);
        Run(bread).ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatGeneric_Keyword"]);
        Run(bread, ("animate-food", false)).ShouldBeEmpty();
        Run(apple).ShouldBeEmpty();
        Run(apple, ("animate-vanilla", true)).ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatGeneric_Keyword"]);
        Run(stew, ("animation-rules", "AngelALCHEnhandIAF")).ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatSoupBowl_Keyword"]);
        Run(bread, ("animation-rules", "AngelALCHEnhandIAF")).ShouldBeEmpty();
        Shown(bread, "[Soup] Bread").ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatStewBowl_Keyword"]);
        Shown(stew, "[Food] Stew").ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatGeneric_Keyword"]);
        Shown(stew, "[Soup] Stew").ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatStewBowl_Keyword"]);

        // the item as a layer that tagged it by hand leaves it
        List<string> Shown(Ingestible food, string name) =>
            [.. animations.Suggest(EffectiveContext.Of(modlist.Context(food), [new Edit(food.FormKey, new SetName(name))], modlist), RecipeAsks.Run(modlist)).Select(s => s.Trait)];
    }

    [Theory]
    [InlineData("INRD:link:EDID equals \"\"", false)]
    [InlineData("not INRD:link:EDID equals \"\"", true)]
    [InlineData("not INRD exists", true)]
    public void AnEmptyValueIsNoValueAtAllAsDelphisDelimitedTextReadsIt(string condition, bool holds)
    {
        var suit = Suit("Gear_Suit");
        var modlist = Modlist();
        modlist.Files[EcoFile] = $"[Plugin]\nid = test\nactiveDefault = true\ntask = Test\n[Rules.ARMO.prefilter]\n* = KEEP\n[Rules.ARMO]\n{condition} = SPECIAL:AddKeyword:ArmorTypePower\n";

        BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == "fis:cs:test").Suggest(modlist.Context(suit), RecipeAsks.Run(modlist)).Count().ShouldBe(holds ? 1 : 0);
    }

    [Fact]
    public void ARepeatedConditionInASectionReadsTheValueOfItsFirstLineAsTIniFileDoes()
    {
        var suit = Suit("Gear_Suit");
        var modlist = Modlist();
        modlist.Files[EcoFile] = "[Plugin]\nid = test\nactiveDefault = true\ntask = Test\n[Rules.ARMO.prefilter]\n* = KEEP\n[Rules.ARMO]\n"
            + "FULL exists = SPECIAL:AddKeyword:ArmorTypePower\nfull exists = SPECIAL:AddKeyword:ECO_HasEntryPoint\n";

        BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == "fis:cs:test").Suggest(modlist.Context(suit), RecipeAsks.Run(modlist))
            .Select(s => s.Trait).ShouldBe(["fis:ComplexSorter.Keyword.ArmorTypePower"]);
    }

    [Fact]
    public void APluginOrRuleFileThatFailsToReadIsLeftOutAndTheRestStillRun()
    {
        var suit = Suit("Gear_Suit");
        var modlist = Modlist();
        modlist.Files["Complex Sorter/Plugins/Damaged.ini"] = "[Plugin]\nid = damaged\n";
        modlist.Files["Complex Sorter/Rules (Mods)/Gear.esp.ini"] = "[Rules.ARMO]\n* = clothes\n";
        modlist.Broken.UnionWith(["Complex Sorter/Plugins/Damaged.ini", "Complex Sorter/Rules (Mods)/Gear.esp.ini"]);

        var recipes = BuiltPatchers.Open("fis", modlist).Recipes;

        recipes.ShouldNotContain(r => r.Type!.Id == "fis:cs:damaged");
        Suggested(recipes.Single(r => r.Type?.Id == EcoType), modlist, suit).Count.ShouldBe(2);
    }

    // the first setting, its choices as id=label joined by |
    private static (string, string, string, string?, string) Choice(IRecipe recipe) =>
        recipe.Settings[0] is ChoiceSetting c ? (c.Id, c.Label, c.Default, c.Description, string.Join('|', c.Choices.Select(x => $"{x.Id}={x.Label}"))) : default;

    private static IRecipe Eco(TestModlist modlist) => BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == EcoType);

    private static List<Suggestion> Suggested(IRecipe recipe, TestModlist modlist, IMajorRecordGetter record, params (string Name, object Value)[] picked) =>
        [.. recipe.Suggest(modlist.Context(record), RecipeAsks.Run(modlist) with { Settings = picked.ToDictionary(p => p.Name, p => p.Value) })];

    // the record as Edits of an earlier layer leave it
    private static List<string> Traits(IRecipe recipe, TestModlist modlist, IMajorRecordGetter record, params Change[] changes) => Traits(recipe, modlist, record, [], changes);

    private static List<string> Traits(IRecipe recipe, TestModlist modlist, IMajorRecordGetter record, (string Name, object Value)[] picked, params Change[] changes) =>
        [.. recipe.Suggest(
            EffectiveContext.Of(modlist.Context(record), changes.Select(c => new Edit(record.FormKey, c)), modlist),
            RecipeAsks.Run(modlist) with { Settings = picked.ToDictionary(p => p.Name, p => p.Value) }).Select(s => s.Trait)];

    private Armor Suit(string editorId)
    {
        var suit = _mod.Armors.AddNew(editorId);
        suit.Name = "Suit";
        suit.Race.SetTo(_human);
        return suit;
    }

    private Ingestible Food(string editorId)
    {
        var food = _mod.Ingestibles.AddNew(editorId);
        food.Name = "Food";
        return food;
    }

    private ConstructibleObject Recipe(string editorId, IMajorRecordGetter created)
    {
        var recipe = _mod.ConstructibleObjects.AddNew(editorId);
        recipe.CreatedObject.SetTo(created.FormKey);
        recipe.WorkbenchKeyword.SetTo(_chemlab);
        return recipe;
    }

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _game, _eco, _mod);
        modlist.Files[EcoFile] = EcoPatcher;
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] = """<TagConfiguration><tags iconLibraryFile="Lib.swf"></tags></TagConfiguration>""";
        return modlist;
    }
}
