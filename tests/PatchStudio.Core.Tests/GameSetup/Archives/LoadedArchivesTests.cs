// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.GameSetup;
using PatchStudio.Core.GameSetup.Archives;
using PatchStudio.Core.GameSetup.LoadOrder;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.Archives;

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
}
