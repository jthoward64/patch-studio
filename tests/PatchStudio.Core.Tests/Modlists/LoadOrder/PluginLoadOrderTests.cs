// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.LoadOrder;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.LoadOrder;

public sealed class PluginLoadOrderTests
{
    [Fact]
    public void OrdersImplicitCreationClubThenPluginsAndChecksMasters()
    {
        using var tree = new TempTree();
        TestPlugins.Write(tree, "game/Data/Skyrim.esm");
        TestPlugins.Write(tree, "game/Data/Update.esm", "Skyrim.esm");
        TestPlugins.Write(tree, "game/Data/ccbgssse001-fish.esm", "Skyrim.esm");
        TestPlugins.Write(tree, "game/Data/A.esp", "Skyrim.esm");
        TestPlugins.Write(tree, "game/Data/B.esp");
        TestPlugins.Write(tree, "game/Data/D.esp", "C.esp");
        TestPlugins.Write(tree, "game/Data/E.esp", "A.esp", "Update.esm");
        TestPlugins.Write(tree, "game/Data/F.esp", "G.esp");
        TestPlugins.Write(tree, "game/Data/G.esp");
        tree.File("game/Data/Junk.esp", "not a plugin");
        tree.File("game/Skyrim.ccc", "ccBGSSSE001-Fish.esm\nccBGSSSE025-AdvDSGS.esm\n");
        var plugins = tree.File("plugins.txt", "# comment\n*A.esp\nB.esp\n*C.esp\n*D.esp\n*E.esp\n*F.esp\n*G.esp\n*Junk.esp\n");

        var order = Build(DataSource.FromGameData(GameRelease.SkyrimSE, tree.Path("game"), plugins));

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
        order.Official.Select(k => k.FileName.String).ShouldBe(["Skyrim.esm", "Update.esm", "ccBGSSSE001-Fish.esm"], ignoreOrder: true);
    }

    [Fact]
    public void ExcludingAModDropsItsPluginsAndTheirDependents()
    {
        using var tree = new TempTree();
        TestPlugins.Write(tree, "game/Data/Skyrim.esm");
        TestPlugins.Write(tree, "Skyrim Special Edition/profiles/P/mods/Armor/Armor.esp", "Skyrim.esm");
        TestPlugins.Write(tree, "Skyrim Special Edition/profiles/P/mods/Patch/Armor - Patch.esp", "Armor.esp");
        tree.File("Skyrim Special Edition/profiles/P/plugins.txt", "*Armor.esp\n*Armor - Patch.esp\n");
        var source = TestAmethyst.Profile(tree, "+Patch\n+Armor\n");

        Build(source).Active.Select(p => p.ModKey.FileName.String).ShouldBe(["Skyrim.esm", "Armor.esp", "Armor - Patch.esp"]);

        var order = Build(source.Excluding(["Armor"]));

        order.Active.Select(p => p.ModKey.FileName.String).ShouldBe(["Skyrim.esm"]);
        order.Dropped.Select(p => (p.ModKey.FileName.String, p.Problem)).ShouldBe(
            [("Armor.esp", PluginProblem.Missing), ("Armor - Patch.esp", PluginProblem.MasterNotLoaded)]);
    }

    private static PluginLoadOrder Build(DataSource source) =>
        PluginLoadOrder.Build(source, DataFileIndex.Build(source));
}
