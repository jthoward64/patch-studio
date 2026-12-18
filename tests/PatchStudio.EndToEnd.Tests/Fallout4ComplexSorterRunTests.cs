// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>A Complex Sorter plugin's Recipe type run in a project, reading records as the project's Edits leave them.</summary>
public sealed class Fallout4ComplexSorterRunTests
{
    private const string EcoPlugin = """
        [Plugin]
        id = cpp_ecoPatcher
        name = ECO Patcher
        type = pluginRecordModifier
        activeDefault = true
        requiredFiles = Dank_ECO.esp
        task = EcoPatcher:Patch records for ECO
        [Settings]
        bArmourINNR = setting:bool:true:"Add missing INNR"
        [Rules.ARMO.prefilter.beforeMain]
        not FULL exists = IGNORE
        $bArmourINNR, not INRD exists = KEEP
        [Rules.ARMO.beforeMain]
        $bArmourINNR, not KEYWORDS contains ArmorTypePower, not INRD exists = SPECIAL:SetFieldRecRef:INRD:INNR:dn_CommonArmor
        $bArmourINNR, KEYWORDS contains ArmorTypePower, not INRD exists = SPECIAL:SetFieldRecRef:INRD:INNR:dn_PowerArmor
        """;

    private const string Tagger = """
        [Plugin]
        id = tagger
        activeDefault = true
        useTagSet = FIS
        [Rules.ALCH]
        EDID contains Stew = food_stew
        * = food
        [TagSet.FIS]
        food_stew=[Soup]
        food=[Food]
        """;

    private const string AngelPlugin = """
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

    [Fact]
    public void AnimationsGoByAFisTagTheUserPickedInTheProject()
    {
        using var tree = new TempTree();
        var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var iaf = new Fallout4Mod(ModKey.FromFileName("ImmersiveAnimationFramework.esp"), Fallout4Release.Fallout4);
        iaf.Keywords.AddNew("IAF_EatSoupBowl_Keyword");
        var gear = new Fallout4Mod(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
        var bread = gear.Ingestibles.AddNew("Gear_Bread");
        bread.Name = "Bread";
        tree.Dir("game/Data/Complex Sorter/Plugins");
        game.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        iaf.WriteToBinary(tree.Path("game/Data/ImmersiveAnimationFramework.esp"));
        gear.WriteToBinary(tree.Path("game/Data/Gear.esp"));
        File.WriteAllText(tree.Path("game/Data/Complex Sorter/Plugins/Tagger.ini"), Tagger);
        File.WriteAllText(tree.Path("game/Data/Complex Sorter/Plugins/Angel_ALCHEnhancements+IAF.ini"), AngelPlugin);
        tree.Dir("game/Data/Interface/ItemSorter");
        File.WriteAllText(
            tree.Path("game/Data/Interface/ItemSorter/FIS (FallUI Item Sorter).xml"),
            """<TagConfiguration><tags iconLibraryFile="Lib.swf"><tag keyword="Soup" icon="I.Soup" /><tag keyword="Food" icon="I.Food" /></tags></TagConfiguration>""");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*ImmersiveAnimationFramework.esp\n*Gear.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
        var ingestible = session.Records.Kind("Ingestible");
        var ask = new SuggestionAsk([.. session.Patchers.Recipes.Where(r => r.Recipe.Type?.Id == "fis:animations")], Running: true);
        List<string> Suggested() =>
            [.. session.RunRecipes(session.Contexts(ingestible, session.Records.Catalog(ingestible).Records), ask, TestContext.Current.CancellationToken).Suggestions.Select(s => s.Trait.QualifiedName)];

        Suggested().ShouldBeEmpty();
        session.Do([new ApplyTrait("fis:Soup", [bread.FormKey])]).Problems.ShouldBeEmpty();
        Suggested().ShouldBe(["fis:ComplexSorter.Keyword.IAF_EatSoupBowl_Keyword"]);
    }

    [Fact]
    public void ChangingAComplexSorterRuleFileARunReadMakesItsLayerStaleThroughItsFiles()
    {
        using var tree = new TempTree();
        var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var gear = new Fallout4Mod(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
        gear.Ingestibles.AddNew("Gear_Stew").Name = "Stew";
        tree.Dir("game/Data/Complex Sorter/Plugins");
        game.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        gear.WriteToBinary(tree.Path("game/Data/Gear.esp"));
        var rules = tree.Path("game/Data/Complex Sorter/Plugins/Tagger.ini");
        File.WriteAllText(rules, Tagger);
        tree.Dir("game/Data/Interface/ItemSorter");
        File.WriteAllText(
            tree.Path("game/Data/Interface/ItemSorter/FIS (FallUI Item Sorter).xml"),
            """<TagConfiguration><tags iconLibraryFile="Lib.swf"><tag keyword="Soup" icon="I.Soup" /><tag keyword="Food" icon="I.Food" /></tags></TagConfiguration>""");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Gear.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
        var ingestible = session.Records.Kind("Ingestible");
        var type = RecipeRunType.Of(session.Patchers).Single(t => t.Id == RecipeType.ItemSorting);
        var run = session.RunRecipes(
            session.Contexts(ingestible, session.Records.Catalog(ingestible).Records), new SuggestionAsk([.. type.Recipes], Running: true), TestContext.Current.CancellationToken);
        run.Suggestions.Select(s => s.Trait.QualifiedName).ShouldBe(["fis:Soup"]);
        session.Generate("run", new GeneratedStep(
            "Run", Core.Export.EspWriter.Id, new LayerRun(type.Id, type.Version, new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = run.Inputs },
            RecipeRuns.Actions([run])));
        ProjectSession Reopened() => new(GameData.Load(modlist.Open().Source), session.Project, session.Folder, BuiltPatchers.All);
        Reopened().StalenessOf("run").Stale.ShouldBeFalse();

        File.WriteAllText(rules, Tagger.Replace("food_stew=[Soup]", "food_stew=[Food]", StringComparison.Ordinal));

        Reopened().StalenessOf("run").Reasons.ShouldBe([StaleReason.Files]);
    }

    [Fact]
    public void ARulesLinkReadsTheLinkedRecordAsTheProjectLeavesIt()
    {
        using var tree = new TempTree();
        var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var chemlab = game.Keywords.AddNew("WorkbenchChemlab");
        game.Keywords.AddNew("Bench_Ammo");
        var gear = new Fallout4Mod(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
        var ammo = gear.Ammunitions.AddNew("Gear_Ammo");
        ammo.Name = "Ammo";
        var recipe = gear.ConstructibleObjects.AddNew("co_Ammo");
        recipe.CreatedObject.SetTo(ammo.FormKey);
        recipe.WorkbenchKeyword.SetTo(chemlab);
        tree.Dir("game/Data/Complex Sorter/Plugins");
        game.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        gear.WriteToBinary(tree.Path("game/Data/Gear.esp"));
        File.WriteAllText(tree.Path("game/Data/Complex Sorter/Plugins/Mover.ini"), """
            [Plugin]
            id = mover
            name = Mover
            type = pluginRecordModifier
            activeDefault = true
            [Rules.COBJ.prefilter.beforeMain]
            BNAM exists = KEEP
            [Rules.COBJ.beforeMain]
            CNAM:link:FULL contains Flagged = SPECIAL:SetFieldRecRef:BNAM:KYWD:Bench_Ammo
            """);
        tree.Dir("game/Data/Interface/ItemSorter");
        File.WriteAllText(tree.Path("game/Data/Interface/ItemSorter/FIS (FallUI Item Sorter).xml"), """<TagConfiguration><tags iconLibraryFile="Lib.swf"></tags></TagConfiguration>""");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Gear.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
        var recipes = session.Records.Kind("ConstructibleObject");
        var ask = new SuggestionAsk([.. session.Patchers.Recipes.Where(r => r.Recipe.Type?.Id == "fis:cs:mover")], Running: true);
        List<string> Suggested() =>
            [.. session.RunRecipes(session.Contexts(recipes, session.Records.Catalog(recipes).Records), ask, TestContext.Current.CancellationToken).Suggestions.Select(s => s.Trait.QualifiedName)];

        Suggested().ShouldBeEmpty();
        session.Do([new AddRule(new Edit(ammo.FormKey, new SetName("Flagged Ammo")))]).Problems.ShouldBeEmpty();
        Suggested().ShouldBe(["fis:ComplexSorter.WorkbenchKeyword.Bench_Ammo"]);
    }

    [Fact]
    public void ANamedListTakesTheTagTheUserPickedForAWeaponItsNamingRuleNames()
    {
        using var tree = new TempTree();
        var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var gear = new Fallout4Mod(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
        var rule = gear.InstanceNamingRules.AddNew("dn_Gear");
        var rifle = gear.Weapons.AddNew("Gear_Rifle");
        rifle.Name = "Rifle";
        rifle.InstanceNaming.SetTo(rule);
        var list = gear.LeveledItems.AddNew("LL_Gear");
        list.OverrideName = "Gear Cache";
        list.Entries = [new LeveledItemEntry { Data = new LeveledItemEntryData { Reference = rifle.ToLink<IItemGetter>(), Count = 1, Level = 1 } }];
        tree.Dir("game/Data/Interface/ItemSorter");
        game.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        gear.WriteToBinary(tree.Path("game/Data/Gear.esp"));
        File.WriteAllText(
            tree.Path("game/Data/Interface/ItemSorter/FIS (FallUI Item Sorter).xml"),
            """<TagConfiguration><tags iconLibraryFile="Lib.swf"><tag keyword="Rifle" icon="I.Rifle" /><tag keyword="Pistol" icon="I.Pistol" /></tags></TagConfiguration>""");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Gear.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
        var lists = session.Records.Kind("LeveledItem");
        var ask = new SuggestionAsk([.. session.Patchers.Recipes.Where(r => r.Patcher.Id == "fis" && r.Recipe.Type?.Id == RecipeType.ItemSorting)], Running: true);
        List<string> Suggested() =>
            [.. session.RunRecipes(session.Contexts(lists, session.Records.Catalog(lists).Records), ask, TestContext.Current.CancellationToken).Suggestions.Select(s => s.Trait.QualifiedName)];

        Suggested().ShouldBeEmpty();
        session.Do([new ApplyTrait("fis:Rifle", [rifle.FormKey])]).Problems.ShouldBeEmpty();
        Suggested().ShouldBe(["fis:Rifle"]);
    }

    [Fact]
    public void EcosRunReadsAKeywordTheUserAddedInTheProject()
    {
        using var tree = new TempTree();
        var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        game.Keywords.AddNew("ArmorTypePower");
        game.InstanceNamingRules.AddNew("dn_CommonArmor");
        game.InstanceNamingRules.AddNew("dn_PowerArmor");
        var eco = new Fallout4Mod(ModKey.FromFileName("Dank_ECO.esp"), Fallout4Release.Fallout4);
        var gear = new Fallout4Mod(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
        var suit = gear.Armors.AddNew("Gear_Suit");
        suit.Name = "Suit";
        tree.Dir("game/Data/Complex Sorter/Plugins");
        game.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        eco.WriteToBinary(tree.Path("game/Data/Dank_ECO.esp"));
        gear.WriteToBinary(tree.Path("game/Data/Gear.esp"));
        File.WriteAllText(tree.Path("game/Data/Complex Sorter/Plugins/ECO_Patcher.ini"), EcoPlugin);
        tree.Dir("game/Data/Interface/ItemSorter");
        File.WriteAllText(tree.Path("game/Data/Interface/ItemSorter/FIS (FallUI Item Sorter).xml"), """<TagConfiguration><tags iconLibraryFile="Lib.swf"></tags></TagConfiguration>""");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Dank_ECO.esp\n*Gear.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
        var armor = session.Records.Kind("Armor");
        var ask = new SuggestionAsk([.. session.Patchers.Recipes.Where(r => r.Recipe.Type?.Id == "fis:eco")], Running: true);
        List<string> Suggested() => [.. session.RunRecipes(session.Contexts(armor, session.Records.Catalog(armor).Records), ask, TestContext.Current.CancellationToken).Suggestions.Select(s => s.Trait.QualifiedName)];

        Suggested().ShouldBe(["fis:ComplexSorter.InstanceNamingRule.dn_CommonArmor"]);
        session.Do([new ApplyTrait("vanilla:ArmorTypePower", [suit.FormKey])]).Problems.ShouldBeEmpty();
        Suggested().ShouldBe(["fis:ComplexSorter.InstanceNamingRule.dn_PowerArmor"]);
    }
}
