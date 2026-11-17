// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup;

public sealed class DataFileIndexTests
{
    [Fact]
    public void HigherLayerWinsRegardlessOfCase()
    {
        using var tree = new TempTree();
        tree.File("game/Data/Meshes/Armor/a.nif", "game");
        tree.File("staging/profiles/P/mods/Mod/meshes/armor/A.NIF", "mod");
        tree.File("staging/profiles/P/overwrite/textures/t.dds", "overwrite");

        var index = DataFileIndex.Build(Profile(tree, "+Mod\n"));

        index.Count.ShouldBe(2);
        index.TryGet(@"MESHES\Armor\a.nif", out var mesh).ShouldBeTrue();
        mesh.Layer.Name.ShouldBe("Mod");
        File.ReadAllText(mesh.FullPath).ShouldBe("mod");
        index.TryGet("textures/t.dds", out var texture).ShouldBeTrue();
        texture.Layer.Kind.ShouldBe(DataLayerKind.Overwrite);
    }

    [Fact]
    public void SkipsLinksDeployedFromModManagerAndAliasDirectories()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "creating symlinks needs a privilege on Windows");
        using var tree = new TempTree();
        tree.File("store/Mod/deployed.esp");
        tree.File("store/Mod/resolved.esp");
        tree.File("elsewhere/user.esp");
        tree.Dir("staging/profiles/P");
        Directory.CreateSymbolicLink(tree.Path("staging/profiles/P/mods"), tree.Path("store"));
        tree.File("game/Data/real.esp");
        tree.File("game/Data/Textures/t.dds");
        File.CreateSymbolicLink(tree.Path("game/Data/deployed.esp"), tree.Path("staging/profiles/P/mods/Mod/deployed.esp"));
        File.CreateSymbolicLink(tree.Path("game/Data/resolved.esp"), tree.Path("store/Mod/resolved.esp"));
        File.CreateSymbolicLink(tree.Path("game/Data/user.esp"), tree.Path("elsewhere/user.esp"));
        Directory.CreateSymbolicLink(tree.Path("game/Data/textures"), "Textures");

        var index = DataFileIndex.Build(Profile(tree, "-Mod\n"));

        index.Files.Select(f => f.Path).ShouldBe(["real.esp", "Textures/t.dds", "user.esp"], ignoreOrder: true);
    }

    [Fact]
    public void GameDataSourceKeepsAllLinks()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "creating symlinks needs a privilege on Windows");
        using var tree = new TempTree();
        tree.File("staging/Mod/deployed.esp");
        tree.Dir("game/Data");
        File.CreateSymbolicLink(tree.Path("game/Data/deployed.esp"), tree.Path("staging/Mod/deployed.esp"));

        DataFileIndex.Build(DataSource.FromGameData(tree.Path("game"), "plugins.txt")).TryGet("deployed.esp", out _).ShouldBeTrue();
    }

    private static DataSource Profile(TempTree tree, string modList)
    {
        tree.File("staging/profiles/P/modlist.txt", modList);
        tree.File("staging/profiles/P/profile_state.json",
            $$$"""{"profile_settings": {"game_path": "{{{tree.Path("game")}}}", "profile_specific_mods": true}}""");
        return DataSource.FromAmethyst(tree.Path("staging"), "P", tree.Path("config"));
    }
}
