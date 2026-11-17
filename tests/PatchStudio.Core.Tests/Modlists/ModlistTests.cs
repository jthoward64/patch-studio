// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists;

public sealed class ModlistTests
{
    [Fact]
    public void OpensWithoutExcludedModsAndReportsMissingOnes()
    {
        using var tree = new TempTree();
        tree.Dir($"{TestAmethyst.Skyrim}/profiles/P/mods/A");
        tree.Dir($"{TestAmethyst.Skyrim}/profiles/P/mods/B");
        TestAmethyst.Profile(tree, "+B\n+A\n");
        var modlist = new Modlist(
            Guid.NewGuid(), "Test", new AmethystProfile(tree.Path(TestAmethyst.Skyrim), "P", tree.Path("config")), ["a", "Gone"]);

        var opened = modlist.Open();

        opened.Source.Mods.Select(m => m.Name).ShouldBe(["B"]);
        opened.MissingExclusions.ShouldBe(["Gone"]);
        opened.Source.PluginsFileMissing.ShouldBeTrue();
    }

    [Fact]
    public void FindsThePluginsFile()
    {
        using var tree = new TempTree();
        tree.Dir("game/Data");
        var plugins = tree.File("plugins.txt");
        var modlist = Modlist.Discovered("Vanilla", new GameDataFolder(GameRelease.SkyrimSE, tree.Path("game"), plugins));

        modlist.Open().Source.PluginsFileMissing.ShouldBeFalse();
    }
}
