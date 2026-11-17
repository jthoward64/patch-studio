// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Modlists.Sources;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists;

public sealed class ModlistContentsTests
{
    [Fact]
    public void ExclusionsDropOnlyThePluginsTheyTakeAway()
    {
        using var tree = new TempTree();
        TestPlugins.Write(tree, "game/Data/Skyrim.esm");
        TestPlugins.Write(tree, "Skyrim Special Edition/profiles/P/mods/Armor/Armor.esp", "Skyrim.esm");
        TestPlugins.Write(tree, "Skyrim Special Edition/profiles/P/mods/Patch/Armor - Patch.esp", "Armor.esp");
        TestPlugins.Write(tree, "Skyrim Special Edition/profiles/P/mods/Broken/Broken.esp", "Absent.esm");
        tree.File("Skyrim Special Edition/profiles/P/plugins.txt", "*Armor.esp\n*Armor - Patch.esp\n*Broken.esp\n");
        TestAmethyst.Profile(tree, "+Broken\n+Patch\n+Armor\n");
        var contents = ModlistContents.Load(new AmethystProfile(tree.Path(TestAmethyst.Skyrim), "P", tree.Path("config")));

        contents.DroppedBy(["armor", "Gone"]).Select(p => (p.ModKey.FileName.String, p.Problem)).ShouldBe(
            [("Armor.esp", PluginProblem.Missing), ("Armor - Patch.esp", PluginProblem.MasterNotLoaded)]);
        contents.DroppedBy([]).ShouldBeEmpty();
    }
}
