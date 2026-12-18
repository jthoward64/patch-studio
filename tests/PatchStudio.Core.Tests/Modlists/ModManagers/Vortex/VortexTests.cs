// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.ModManagers.Vortex;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Vortex;

public sealed class VortexTests
{
    [Fact]
    public void ManifestDecidesWinnersAndHidesDeployedFiles()
    {
        using var tree = new TempTree();
        tree.File("staging/ModA/meshes/a.nif", "a");
        tree.File("staging/ModA/meshes/shared.nif", "loser");
        tree.File("staging/ModB/meshes/shared.nif", "winner");
        tree.File("staging/ModB/Data/SKSE/Plugins/x.dll");
        tree.File("staging/ModB/b.esp");
        tree.File("game/Data/meshes/a.nif", "deployed");
        tree.File("game/Data/meshes/shared.nif", "deployed");
        tree.File("game/Data/meshes/shared.nif.vortex_backup", "vanilla");
        tree.File("game/Data/meshes/__folder_managed_by_vortex");
        tree.File("game/Data/Skyrim.esm");
        tree.File("game/Data/BodySlide/out.nif");
        Manifest(tree, "game/Data/vortex.deployment.json",
            ("meshes/a.nif", "ModA", null), ("meshes\\shared.nif", "ModB", null), ("b.esp", "ModB", "sub"), ("gone.esp", "ModA", null));
        Manifest(tree, "game/vortex.deployment.dinput.json", ("Data/SKSE/Plugins/x.dll", "ModB", null), ("d3d11.dll", "ModB", null));

        var source = VortexSource.FromManifests(GameRelease.SkyrimSE, tree.Path("game"), "plugins.txt");
        var index = DataFileIndex.Build(source);

        index.Files.Select(f => (f.Path, f.Layer.Name)).ShouldBe(
        [
            ("meshes/a.nif", "ModA"),
            ("meshes/shared.nif", "ModB"),
            ("sub/b.esp", "ModB"),
            ("SKSE/Plugins/x.dll", "ModB"),
            ("Skyrim.esm", "Data"),
            ("BodySlide/out.nif", "Data"),
        ], ignoreOrder: true);
        index.TryGet("meshes/shared.nif", out var shared).ShouldBeTrue();
        File.ReadAllText(shared.FullPath).ShouldBe("winner");
        source.ModsDirectory.ShouldBe(tree.Path("staging"));
    }

    [Theory]
    [InlineData("Meshes/a.nif")]
    [InlineData("meshes/a.nif")]
    public void OfAModsPathsThatDifferInCaseTheOneInTheManifestWins(string deployed)
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "needs a case-sensitive file system");
        using var tree = new TempTree();
        tree.File("staging/Mod/Meshes/a.nif", "Meshes/a.nif");
        tree.File("staging/Mod/meshes/a.nif", "meshes/a.nif");
        tree.Dir("game/Data");
        Manifest(tree, "game/Data/vortex.deployment.json", (deployed, "Mod", null));

        DataFileIndex.Build(VortexSource.FromManifests(GameRelease.SkyrimSE, tree.Path("game"), "plugins.txt")).TryGet("meshes/a.nif", out var mesh).ShouldBeTrue();

        File.ReadAllText(mesh.FullPath).ShouldBe(deployed);
    }

    [Fact]
    public void StagingPathResolvesThroughWine()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Z: is Wine's root mapping");
        using var tree = new TempTree();
        tree.File("staging/Mod/a.esp");
        tree.Dir("game/Data");
        var z = "Z:" + tree.Path("staging").Replace('/', '\\');
        tree.File("game/Data/vortex.deployment.json", JsonSerializer.Serialize(new
        {
            stagingPath = z,
            files = new[] { new { relPath = "a.esp", source = "Mod" } },
        }));

        var source = VortexSource.FromManifests(GameRelease.SkyrimSE, tree.Path("game"), "plugins.txt");

        source.Layers[1].Root.ShouldBe(tree.Path("staging/Mod"));
        source.ManagedRoots.ShouldContain(tree.Path("staging"));
        source.ModsDirectory.ShouldBe(tree.Path("staging"));
    }

    [Fact]
    public void NoManifestIsJustGameData()
    {
        using var tree = new TempTree();
        tree.File("game/Data/Skyrim.esm");

        var source = VortexSource.FromManifests(GameRelease.SkyrimSE, tree.Path("game"), "plugins.txt");

        source.Layers.ShouldHaveSingleItem().Kind.ShouldBe(DataLayerKind.Game);
        source.ModsDirectory.ShouldBeNull();
    }

    private static void Manifest(TempTree tree, string path, params (string RelPath, string Source, string? Target)[] files) =>
        tree.File(path, JsonSerializer.Serialize(new
        {
            version = 1,
            stagingPath = tree.Path("staging"),
            files = files.Select(f => new { relPath = f.RelPath, source = f.Source, target = f.Target ?? "", time = 0 }),
        }));
}
