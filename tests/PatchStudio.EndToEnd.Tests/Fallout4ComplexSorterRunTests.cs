// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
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
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), BuiltPatchers.All);
        var armor = session.Records.Kind("Armor");
        var ask = new SuggestionAsk([.. session.Patchers.Recipes.Where(r => r.Recipe.Type?.Id == "fis:eco")], Running: true);
        List<string> Suggested() => [.. session.RunRecipes(session.Contexts(armor, session.Records.Catalog(armor).Records), ask, TestContext.Current.CancellationToken).Suggestions.Select(s => s.Trait.QualifiedName)];

        Suggested().ShouldBe(["fis:ComplexSorter.InstanceNamingRule.dn_CommonArmor"]);
        session.Do([new ApplyTrait("vanilla:ArmorTypePower", [suit.FormKey])]).Problems.ShouldBeEmpty();
        Suggested().ShouldBe(["fis:ComplexSorter.InstanceNamingRule.dn_PowerArmor"]);
    }
}
