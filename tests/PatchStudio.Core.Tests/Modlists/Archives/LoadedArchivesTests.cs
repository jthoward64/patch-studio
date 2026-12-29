// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Archives;
using PatchStudio.Core.Modlists.LoadOrder;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Archives;

public sealed class LoadedArchivesTests
{
    [Fact]
    public void IniArchivesThenPluginArchivesInLoadOrder()
    {
        using var tree = new TempTree();
        foreach (var plugin in new[] { "Skyrim.esm", "A.esp", "B.esp", "Off.esp" })
        {
            TestPlugins.Write(tree, "game/Data/" + plugin);
        }
        foreach (var archive in new[]
        {
            "Skyrim - Misc.bsa", "Skyrim - Textures0.bsa", "Unlisted.bsa", "A - Textures.bsa", "A.bsa", "A - Meshes.bsa",
            "B.bsa", "Off.bsa", "Skyrim.bsa", "sub/A.bsa",
        })
        {
            tree.File("game/Data/" + archive);
        }
        tree.File("game/Skyrim_Default.ini", "[Archive]\nsResourceArchiveList=Skyrim - Misc.bsa, Missing.bsa\n");
        tree.File("inis/Skyrim.ini", "[archive]\nsResourceArchiveList2 = Skyrim - Textures0.bsa\n");
        var plugins = tree.File("plugins.txt", "*B.esp\n*A.esp\nOff.esp\n");
        var source = DataSource.FromGameData(GameRelease.SkyrimSE, tree.Path("game"), plugins, tree.Path("inis"));
        var loose = DataFileIndex.Build(source);

        var archives = LoadedArchives.Select(source, loose, PluginLoadOrder.Build(source, loose));

        archives.Select(a => a.Path).ShouldBe(
            ["Skyrim - Misc.bsa", "Skyrim - Textures0.bsa", "Skyrim.bsa", "B.bsa", "A.bsa", "A - Textures.bsa", "A - Meshes.bsa"]);
    }

    [Fact]
    public void APluginWhoseNameHasADashLoadsTheArchivesNamedAfterItsWholeName()
    {
        using var tree = new TempTree();
        foreach (var plugin in new[] { "Skyrim.esm", "C - Long Name.esp" })
        {
            TestPlugins.Write(tree, "game/Data/" + plugin);
        }
        foreach (var archive in new[] { "C - Long Name - Textures.bsa", "C - Long Name.bsa", "C - Other.bsa" })
        {
            tree.File("game/Data/" + archive);
        }
        var plugins = tree.File("plugins.txt", "*C - Long Name.esp\n");
        var source = DataSource.FromGameData(GameRelease.SkyrimSE, tree.Path("game"), plugins, tree.Path("inis"));
        var loose = DataFileIndex.Build(source);

        var archives = LoadedArchives.Select(source, loose, PluginLoadOrder.Build(source, loose));

        archives.Select(a => a.Path).ShouldBe(["C - Long Name.bsa", "C - Long Name - Textures.bsa"]);
    }

    [Theory]
    [InlineData("Fallout4 - Meshes.ba2", new[] { "Fallout4 - Meshes.ba2", "Fallout4 - Other.ba2" })]
    [InlineData("Fallout4 - Meshes.ba2, Fallout4 - Nvflex.ba2", new[] { "Fallout4 - Meshes.ba2", "Fallout4 - Nvflex.ba2", "Fallout4 - Other.ba2" })]
    public void TheArchiveOfFallout4sFlexDebrisIsLoadedOnlyWhenTheIniListsIt(string listed, string[] loaded)
    {
        using var tree = new TempTree();
        TestPlugins.Write(tree, "game/Data/Fallout4.esm");
        foreach (var archive in new[] { "Fallout4 - Meshes.ba2", "Fallout4 - Nvflex.ba2", "Fallout4 - Other.ba2" })
        {
            tree.File("game/Data/" + archive);
        }
        tree.File("game/Fallout4_Default.ini", $"[Archive]\nsResourceArchiveList={listed}\n");
        var source = DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", ""), tree.Path("inis"));
        var loose = DataFileIndex.Build(source);

        LoadedArchives.Select(source, loose, PluginLoadOrder.Build(source, loose)).Select(a => a.Path).ShouldBe(loaded);
    }
}
