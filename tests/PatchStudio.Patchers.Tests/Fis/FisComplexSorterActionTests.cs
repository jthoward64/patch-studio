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
    private const string EcoType = "fis:cs:cpp_ecoPatcher";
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

        Suggested(eco, modlist, suit).ShouldBe(
        [
            new Suggestion("fis:ComplexSorter.Keyword.ECO_HasEntryPoint", EcoReason),
            new Suggestion("fis:ComplexSorter.AttachParentSlot.ap_any_ECO_EE", EcoReason),
            new Suggestion("fis:ComplexSorter.InstanceNamingRule.dn_CommonArmor", EcoReason),
        ]);
        Suggested(eco, modlist, suit, ("bArmourEntry", false)).Select(s => s.Trait).ShouldBe(["fis:ComplexSorter.InstanceNamingRule.dn_CommonArmor"]);
        Suggested(eco, modlist, suit, ("bArmourEntry", false), ("bArmourINNR", false)).ShouldBeEmpty();
        eco.Suggest(modlist.Context(suit), RecipeAsk.Shown).ShouldBeEmpty();
        eco.Suggest(modlist.Context(suit), RecipeAsks.Run("fis:ComplexSorter.Keyword.ECO_HasEntryPoint")).Select(s => s.Trait).ShouldNotContain("fis:ComplexSorter.Keyword.ECO_HasEntryPoint");
    }

    [Fact]
    public void EcosTypeIsThePluginsOwnWithItsSettingsRecordTypesAndChanges()
    {
        var recipes = BuiltPatchers.Open("fis", Modlist()).Recipes;
        var eco = recipes.Single(r => r.Type?.Id == EcoType);

        (eco.Type, eco.Info.DisplayName).ShouldBe((new RecipeType(EcoType, "ECO Patcher", "Equipment and Crafting Overhaul (ECO) Patcher"), "ECO Patcher"));
        eco.RecordTypes.ShouldBe(["Armor", "ConstructibleObject", "Weapon"], ignoreOrder: true);
        eco.Traits.ShouldBe(
        [
            "fis:ComplexSorter.Keyword.ECO_HasEntryPoint", "fis:ComplexSorter.AttachParentSlot.ap_any_ECO_EE", "fis:ComplexSorter.InstanceNamingRule.dn_CommonArmor",
            "fis:ComplexSorter.InstanceNamingRule.dn_PowerArmor", "fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo", "fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Utility",
            "fis:ComplexSorter.InstanceNamingRule.dn_CommonGun",
        ], ignoreOrder: true);
        eco.Settings.Take(3).ShouldBe(
        [
            new ToggleSetting("cpp_ecoPatcher:bArmourEntry", "Add Entry Point Keyword", true,
                "Apply the keyword to all items globally instead of having to apply it to each instance of an item individually in game."),
            new ToggleSetting("cpp_ecoPatcher:bArmourINNR", "Add missing INNR", true),
            new ToggleSetting("cpp_ecoPatcher:bWeaponEntry", "Add Entry Point Keyword", true),
        ]);
        recipes.Count(r => r.Type?.Id.StartsWith("fis:cs:", StringComparison.Ordinal) == true).ShouldBe(1);
        recipes.Single(r => r.Type?.Id == RecipeType.ItemSorting).Traits.ShouldNotContain(t => t.Contains("ComplexSorter", StringComparison.Ordinal));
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
            ["fis:ComplexSorter.Keyword.ECO_HasEntryPoint", "fis:ComplexSorter.AttachParentSlot.ap_any_ECO_EE", "fis:ComplexSorter.InstanceNamingRule.dn_CommonGun"]);
    }

    [Fact]
    public void EcosRunMovesAModsAmmoRecipeFromTheChemStationAndAnAidRecipeOnlyWhenItsSettingIsOn()
    {
        var ammo = _mod.Ammunitions.AddNew("Gear_Ammo");
        var stim = _mod.Ingestibles.AddNew("Gear_Stim");
        var ammoRecipe = Recipe("co_Ammo", ammo);
        var stimRecipe = Recipe("co_Stim", stim);
        var vanilla = _game.ConstructibleObjects.AddNew("co_Vanilla");
        vanilla.CreatedObject.SetTo(ammo);
        vanilla.WorkbenchKeyword.SetTo(_chemlab);
        var modlist = Modlist();
        var eco = Eco(modlist);

        Suggested(eco, modlist, ammoRecipe).ShouldBe([new Suggestion("fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo", EcoReason)]);
        Suggested(eco, modlist, stimRecipe).ShouldBeEmpty();
        Suggested(eco, modlist, stimRecipe, ("bAlch", true)).Select(s => s.Trait).ShouldBe(["fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Utility"]);
        Suggested(eco, modlist, vanilla).ShouldBeEmpty();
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
        var keyword = Trait("ComplexSorter.Keyword.ECO_HasEntryPoint");
        var slot = Trait("ComplexSorter.AttachParentSlot.ap_any_ECO_EE");
        var naming = Trait("ComplexSorter.InstanceNamingRule.dn_CommonArmor");
        var bench = Trait("ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo");
        var missing = Trait("ComplexSorter.InstanceNamingRule.dn_PowerArmor");

        (keyword.Info.Category, keyword.Info.DisplayName, keyword.Info.Description).ShouldBe(("ECO Patcher", "ECO Has Entry Point", "Complex Sorter's ECO Patcher gives the record this keyword"));
        keyword.Expand(modlist.Context(suit)).ShouldBe([new Edit(suit.FormKey, new AddKeyword(new KeywordForm(_eco.Keywords.Single(k => k.EditorID == "ECO_HasEntryPoint").FormKey)))]);
        slot.Expand(modlist.Context(suit)).ShouldBe([new Edit(suit.FormKey, new AddAttachParentSlot(_eco.Keywords.Single(k => k.EditorID == "ap_any_ECO_EE").FormKey))]);
        naming.Expand(modlist.Context(suit)).ShouldBe([new Edit(suit.FormKey, new SetLink(RecordLink.InstanceNamingRule, _game.InstanceNamingRules.Single(r => r.EditorID == "dn_CommonArmor").FormKey))]);
        bench.Expand(modlist.Context(recipe)).ShouldBe([new Edit(recipe.FormKey, new SetLink(RecordLink.WorkbenchKeyword, _eco.Keywords.Single(k => k.EditorID == "ECO_BenchModes_Ammo").FormKey))]);
        (bench.AppliesTo(modlist.Context(recipe)), bench.AppliesTo(modlist.Context(suit)), slot.AppliesTo(modlist.Context(suit))).ShouldBe((true, false, true));
        (missing.AppliesTo(modlist.Context(power)), missing.Expand(modlist.Context(power)).Any()).ShouldBe((false, false));
        Suggested(session.Recipes.Single(r => r.Type?.Id == EcoType), modlist, power).Select(s => s.Trait).ShouldBe(
            ["fis:ComplexSorter.Keyword.ECO_HasEntryPoint", "fis:ComplexSorter.AttachParentSlot.ap_any_ECO_EE"]);
        session.Layout.ShouldBeOfType<TraitSection>().Children.OfType<TraitCheckboxes>().Single(c => c.Name == "ECO Patcher").Traits.ShouldBe(
        [
            "ComplexSorter.Keyword.ECO_HasEntryPoint", "ComplexSorter.AttachParentSlot.ap_any_ECO_EE", "ComplexSorter.InstanceNamingRule.dn_CommonArmor",
            "ComplexSorter.InstanceNamingRule.dn_PowerArmor", "ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo", "ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Utility",
            "ComplexSorter.InstanceNamingRule.dn_CommonGun",
        ]);
        // the RecordScript rule is not applied
        log.Lines.ShouldHaveSingleItem().ShouldContain("Left out 1 Complex Sorter rules", Case.Sensitive);
    }

    [Fact]
    public void AngelsPluginOffByDefaultRunsAsItsOwnTypeAddingAnimationKeywordsAfterTheTagIsFoundAndEndingItsSet()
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
        var angel = recipes.Single(r => r.Type?.Id == "fis:cs:AngelALCHEnhandIAF");
        List<string> Run(Ingestible food, params (string, object)[] settings) =>
            [.. angel.Suggest(modlist.Context(food), RecipeAsks.Run() with { Settings = settings.ToDictionary(s => s.Item1, s => s.Item2) }).Select(s => s.Trait)];

        Run(stew).ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatSoupBowl_Keyword", "fis:ComplexSorter.Keyword.HC_SustenanceType_QuenchesThirst"]);
        Run(bowl).ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatSoupBowl_Keyword"]);
        Run(bread).ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatGeneric_Keyword"]);
        Run(bread, ("AngelALCHEnhandIAF:bFood", false)).ShouldBeEmpty();
        Run(animated).ShouldBeEmpty();
        angel.Settings.ShouldBe([new ToggleSetting("AngelALCHEnhandIAF:bFood", "Add animations to eatables", true)]);
        recipes.Single(r => r.Type?.Id == RecipeType.ItemSorting).Suggest(modlist.Context(stew), RecipeAsk.Shown).Single().Trait.ShouldBe("fis:Soup");
        recipes.ShouldNotContain(r => r.Type!.Id == "fis:cs:tagger");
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

        BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == "fis:cs:test").Suggest(modlist.Context(suit), RecipeAsks.Run()).Count().ShouldBe(holds ? 1 : 0);
    }

    [Fact]
    public void ARepeatedConditionInASectionReadsTheValueOfItsFirstLineAsTIniFileDoes()
    {
        var suit = Suit("Gear_Suit");
        var modlist = Modlist();
        modlist.Files[EcoFile] = "[Plugin]\nid = test\nactiveDefault = true\ntask = Test\n[Rules.ARMO.prefilter]\n* = KEEP\n[Rules.ARMO]\n"
            + "FULL exists = SPECIAL:AddKeyword:ArmorTypePower\nfull exists = SPECIAL:AddKeyword:ECO_HasEntryPoint\n";

        BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == "fis:cs:test").Suggest(modlist.Context(suit), RecipeAsks.Run())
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
        Suggested(recipes.Single(r => r.Type?.Id == EcoType), modlist, suit).Count.ShouldBe(3);
    }

    private static IRecipe Eco(TestModlist modlist) => BuiltPatchers.Open("fis", modlist).Recipes.Single(r => r.Type?.Id == EcoType);

    private static List<Suggestion> Suggested(IRecipe recipe, TestModlist modlist, IMajorRecordGetter record, params (string Name, object Value)[] picked) =>
        [.. recipe.Suggest(modlist.Context(record), RecipeAsks.Run() with { Settings = picked.ToDictionary(p => $"cpp_ecoPatcher:{p.Name}", p => p.Value) })];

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
