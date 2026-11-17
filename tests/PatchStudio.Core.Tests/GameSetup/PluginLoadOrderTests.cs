// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.GameSetup;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup;

public sealed class PluginLoadOrderTests
{
    [Fact]
    public void OrdersImplicitCreationClubThenPluginsAndChecksMasters()
    {
        using var tree = new TempTree();
        Plugin(tree, "game/Data/Skyrim.esm");
        Plugin(tree, "game/Data/Update.esm", "Skyrim.esm");
        Plugin(tree, "game/Data/ccbgssse001-fish.esm", "Skyrim.esm");
        Plugin(tree, "game/Data/A.esp", "Skyrim.esm");
        Plugin(tree, "game/Data/B.esp");
        Plugin(tree, "game/Data/D.esp", "C.esp");
        Plugin(tree, "game/Data/E.esp", "A.esp", "Update.esm");
        Plugin(tree, "game/Data/F.esp", "G.esp");
        Plugin(tree, "game/Data/G.esp");
        tree.File("game/Data/Junk.esp", "not a plugin");
        tree.File("game/Skyrim.ccc", "ccBGSSSE001-Fish.esm\nccBGSSSE025-AdvDSGS.esm\n");
        var plugins = tree.File("plugins.txt", "# comment\n*A.esp\nB.esp\n*C.esp\n*D.esp\n*E.esp\n*F.esp\n*G.esp\n*Junk.esp\n");

        var order = Build(DataSource.FromGameData(tree.Path("game"), plugins));

        order.Plugins.Select(p => (p.ModKey.FileName.String, p.Active, p.Problem)).ShouldBe(
        [
            ("Skyrim.esm", true, null),
            ("Update.esm", true, null),
            ("ccBGSSSE001-Fish.esm", true, null),
            ("A.esp", true, null),
            ("B.esp", false, null),
            ("C.esp", false, PluginProblem.Missing),
            ("D.esp", false, PluginProblem.MasterNotLoaded),
            ("E.esp", true, null),
            ("F.esp", false, PluginProblem.MasterNotLoaded),
            ("G.esp", true, null),
            ("Junk.esp", false, PluginProblem.Unreadable),
        ]);
        order.Plugins.Single(p => p.ModKey.FileName == "D.esp").Master.ShouldBe(ModKey.FromFileName("C.esp"));
        order.Plugins.Single(p => p.ModKey.FileName == "E.esp").Masters.ShouldBe([ModKey.FromFileName("A.esp"), ModKey.FromFileName("Update.esm")], ignoreOrder: true);
        order.Dropped.Select(p => p.ModKey.FileName.String).ShouldBe(["C.esp", "D.esp", "F.esp", "Junk.esp"]);
    }

    [Fact]
    public void ExcludingAModDropsItsPluginsAndTheirDependents()
    {
        using var tree = new TempTree();
        Plugin(tree, "game/Data/Skyrim.esm");
        Plugin(tree, "staging/profiles/P/mods/Armor/Armor.esp", "Skyrim.esm");
        Plugin(tree, "staging/profiles/P/mods/Patch/Armor - Patch.esp", "Armor.esp");
        tree.File("staging/profiles/P/modlist.txt", "+Patch\n+Armor\n");
        tree.File("staging/profiles/P/plugins.txt", "*Armor.esp\n*Armor - Patch.esp\n");
        tree.File("staging/profiles/P/profile_state.json",
            $$$"""{"profile_settings": {"game_path": "{{{tree.Path("game")}}}", "profile_specific_mods": true}}""");
        var source = DataSource.FromAmethyst(tree.Path("staging"), "P", tree.Path("config"));

        Build(source).Active.Select(p => p.ModKey.FileName.String).ShouldBe(["Skyrim.esm", "Armor.esp", "Armor - Patch.esp"]);

        var order = Build(source.Excluding(["Armor"]));

        order.Active.Select(p => p.ModKey.FileName.String).ShouldBe(["Skyrim.esm"]);
        order.Dropped.Select(p => (p.ModKey.FileName.String, p.Problem)).ShouldBe(
            [("Armor.esp", PluginProblem.Missing), ("Armor - Patch.esp", PluginProblem.MasterNotLoaded)]);
    }

    private static PluginLoadOrder Build(DataSource source) =>
        PluginLoadOrder.Build(GameRelease.SkyrimSE, source, DataFileIndex.Build(source));

    private static void Plugin(TempTree tree, string relative, params string[] masters)
    {
        var path = tree.File(relative);
        var mod = new SkyrimMod(ModKey.FromFileName(Path.GetFileName(path)), SkyrimRelease.SkyrimSE);
        foreach (var master in masters)
        {
            mod.ModHeader.MasterReferences.Add(new MasterReference { Master = ModKey.FromFileName(master) });
        }
        mod.WriteToBinary(path, new BinaryWriteParameters { MastersListContent = MastersListContentOption.NoCheck });
    }
}
