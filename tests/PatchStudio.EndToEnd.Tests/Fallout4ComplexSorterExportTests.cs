// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>A Complex Sorter plugin's action, applied in a project as a FIS Trait, written to the exported plugin.</summary>
public sealed class Fallout4ComplexSorterExportTests
{
    private const string MovePlugin = """
        [Plugin]
        id = cpp_ecoPatcher
        name = ECO Patcher
        type = pluginRecordModifier
        activeDefault = true
        requiredFiles = Dank_ECO.esp
        [Rules.COBJ.beforeMain]
        CNAM:link:"Record Header\Signature" equals AMMO = SPECIAL:SetFieldRecRef:BNAM:KYWD:ECO_BenchModes_Ammo
        """;

    [Fact]
    public void AWorkbenchMoveAppliedInAProjectWritesTheRecipesNewWorkbenchToThePlugin()
    {
        using var tree = new TempTree();
        var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var chemlab = game.Keywords.AddNew("WorkbenchChemlab");
        var eco = new Fallout4Mod(ModKey.FromFileName("Dank_ECO.esp"), Fallout4Release.Fallout4);
        var bench = eco.Keywords.AddNew("ECO_BenchModes_Ammo");
        var gear = new Fallout4Mod(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);
        var ammo = gear.Ammunitions.AddNew("Gear_Ammo");
        var recipe = gear.ConstructibleObjects.AddNew("co_Ammo");
        recipe.CreatedObject.SetTo(ammo.FormKey);
        recipe.WorkbenchKeyword.SetTo(chemlab);
        tree.Dir("game/Data/Complex Sorter/Plugins");
        game.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        eco.WriteToBinary(tree.Path("game/Data/Dank_ECO.esp"));
        gear.WriteToBinary(tree.Path("game/Data/Gear.esp"));
        File.WriteAllText(tree.Path("game/Data/Complex Sorter/Plugins/ECO_Patcher.ini"), MovePlugin);
        tree.Dir("game/Data/Interface/ItemSorter");
        File.WriteAllText(tree.Path("game/Data/Interface/ItemSorter/FIS (FallUI Item Sorter).xml"), """<TagConfiguration><tags iconLibraryFile="Lib.swf"></tags></TagConfiguration>""");
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Dank_ECO.esp\n*Gear.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);

        session.Do([new ApplyTrait("fis:ComplexSorter.WorkbenchKeyword.ECO_BenchModes_Ammo", [recipe.FormKey])]).Problems.ShouldBeEmpty();
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        written.ConstructibleObjects.Single().WorkbenchKeyword.FormKey.ShouldBe(bench.FormKey);
    }
}
