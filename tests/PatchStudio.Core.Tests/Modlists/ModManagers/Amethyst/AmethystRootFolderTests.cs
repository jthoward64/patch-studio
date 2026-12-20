// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using Shouldly;
using static PatchStudio.Tests.Support.TestAmethyst;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Amethyst;

public sealed class AmethystRootFolderTests
{
    [Theory]
    [InlineData("rootFolder=true")]
    [InlineData("rootfolder = True")]
    [InlineData("rootFolder=1")]
    [InlineData("rootFolder=yes")]
    public void OnlyTheDataFolderOfAModForTheGameRootIsGameData(string flag)
    {
        using var tree = new TempTree();
        tree.File($"{Mod}/meta.ini", $"[General]\nmodid=5\n{flag}\n");
        tree.File($"{Mod}/f4se_loader.exe");
        tree.File($"{Mod}/textures/t.dds");
        tree.File($"{Mod}/data/Scripts/a.pex");
        tree.File($"{Mod}/Data/changes.md");

        Paths(tree).ShouldBe(["Scripts/a.pex"]);
        DataFileIndex.Build(Profile(tree, "+Mod\n")).GameFiles.ShouldBe(["f4se_loader.exe", "textures/t.dds"], ignoreOrder: true);
    }

    [Fact]
    public void AModNotFlaggedIsDeployedToData()
    {
        using var tree = new TempTree();
        tree.File($"{Mod}/meta.ini", "[General]\nrootFolder=false\n");
        tree.File($"{Mod}/textures/t.dds");

        Paths(tree).ShouldBe(["textures/t.dds"]);
    }

    [Fact]
    public void ModsForTheGameRootWinOverLaterModsAndOverwriteInTheirOwnOrder()
    {
        using var tree = new TempTree();
        foreach (var mod in new[] { "RootLow", "RootHigh" })
        {
            tree.File($"{Skyrim}/profiles/P/mods/{mod}/meta.ini", "[General]\nrootFolder=true\n");
            tree.File($"{Skyrim}/profiles/P/mods/{mod}/Data/Scripts/both.pex");
        }
        tree.File($"{Skyrim}/profiles/P/mods/RootLow/Data/Scripts/low.pex");
        tree.File($"{Skyrim}/profiles/P/mods/Top/Scripts/low.pex");
        tree.File($"{Skyrim}/profiles/P/overwrite/Scripts/low.pex");
        tree.File($"{Skyrim}/profiles/P/overwrite/Scripts/both.pex");

        var index = DataFileIndex.Build(Profile(tree, "+Top\n+RootHigh\n+RootLow\n"));

        index.Files.Select(f => (f.Path, f.Layer.Name)).ShouldBe([("Scripts/low.pex", "RootLow"), ("Scripts/both.pex", "RootHigh")], ignoreOrder: true);
    }
}
