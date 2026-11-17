// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists;

public sealed class DataSourceTests
{
    [Fact]
    public void GameDataIsSingleLayer()
    {
        var source = DataSource.FromGameData(GameRelease.SkyrimSE, "/games/Fallout 4", "/prefix/plugins.txt");

        var layer = source.Layers.ShouldHaveSingleItem();
        layer.Kind.ShouldBe(DataLayerKind.Game);
        layer.Root.ShouldBe(Path.Combine("/games/Fallout 4", "Data"));
        source.PluginsFile.ShouldBe("/prefix/plugins.txt");
        source.ManagedRoots.ShouldBeEmpty();
    }

    [Fact]
    public void GameDataIndexesEverything()
    {
        using var tree = new TempTree();
        tree.File("game/Data/meta.ini");
        tree.File("game/Data/.hidden");
        tree.File("game/Data/Root/x.dll");

        var index = DataFileIndex.Build(DataSource.FromGameData(GameRelease.SkyrimSE, tree.Path("game"), "plugins.txt"));

        index.Files.Select(f => f.Path).ShouldBe(["meta.ini", ".hidden", "Root/x.dll"], ignoreOrder: true);
    }

    [Fact]
    public void ExcludingFoldersDropsTheModsInThem()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/A");
        tree.Dir($"{mods}/B");
        var source = TestAmethyst.Profile(tree, "+B\n+A\n");

        source.ExcludingFolders([tree.Path($"{mods}/B/../A/")]).Mods.Select(m => m.Name).ShouldBe(["B"]);
    }
}
