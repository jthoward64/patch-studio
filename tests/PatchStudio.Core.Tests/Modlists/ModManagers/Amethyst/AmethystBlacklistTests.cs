// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using Shouldly;
using static PatchStudio.Tests.Support.TestAmethyst;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Amethyst;

public sealed class AmethystBlacklistTests
{
    [Fact]
    public void NamesAmethystNeverDeploysAreNotGameDataInAModOrOverwrite()
    {
        using var tree = new TempTree();
        foreach (var root in new[] { Mod, $"{Skyrim}/profiles/P/overwrite" })
        {
            tree.File($"{root}/docs/Info.xml");
            tree.File($"{root}/docs/00 README first.TXT");
            tree.File($"{root}/changes.md");
            tree.File($"{root}/Nexus.url");
            tree.File($"{root}/backup.zip");
            tree.File($"{root}/Scripts/SRC/a.psc");
            tree.File($"{root}/Data/src/b.psc");
        }
        tree.File($"{Mod}/Scripts/Source/a.psc");
        tree.File($"{Mod}/src.txt");
        tree.File($"{Mod}/docs/info.xml.bak");

        Paths(tree).ShouldBe(["Scripts/Source/a.psc", "src.txt", "docs/info.xml.bak"], ignoreOrder: true);
    }

    [Fact]
    public void AnIgnoredFileLeavesTheLowerModsCopy()
    {
        using var tree = new TempTree();
        tree.File("game/Data/Scripts/Source/User/Readme.txt", "game");
        tree.File($"{Mod}/Scripts/Source/User/Readme.txt", "mod");

        DataFileIndex.Build(Profile(tree, "+Mod\n")).TryGet("scripts/source/user/readme.txt", out var file).ShouldBeTrue();

        file.Layer.Kind.ShouldBe(DataLayerKind.Game);
    }

    [Fact]
    public void TheGamesOverridesTurnNamesOffAndAddOthers()
    {
        using var tree = new TempTree();
        tree.File($"config/games/{Skyrim}/conflict_blacklist.json", /*lang=json*/ """
            {"files": [" *.PSD "], "folders": ["work*"], "disabled_files": ["*READ*.txt"], "disabled_folders": ["src"], "conflict_only_files": ["*.nif"]}
            """);
        tree.File($"{Mod}/readme.txt");
        tree.File($"{Mod}/src/a.psc");
        tree.File($"{Mod}/meshes/a.nif");
        tree.File($"{Mod}/a.md");
        tree.File($"{Mod}/textures/a.psd");
        tree.File($"{Mod}/textures/Workfiles/a.dds");

        Paths(tree).ShouldBe(["readme.txt", "src/a.psc", "meshes/a.nif"], ignoreOrder: true);
    }
}
