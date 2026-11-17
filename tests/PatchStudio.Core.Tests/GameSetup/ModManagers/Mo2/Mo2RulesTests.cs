// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup;
using PatchStudio.Core.GameSetup.ModManagers.Mo2;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.ModManagers.Mo2;

public sealed class Mo2RulesTests
{
    [Fact]
    public void HidesSkippedSuffixesDirectoriesAndManagerFiles()
    {
        using var tree = new TempTree();
        var ini = TestMo2.Instance(tree, "+Mod\n");
        tree.File("MO2/mods/Mod/meshes/a.nif");
        tree.File("MO2/mods/Mod/meshes/b.nif.MOHIDDEN");
        tree.File("MO2/mods/Mod/textures.mohidden/t.dds");
        tree.File("MO2/mods/Mod/.git/HEAD");
        tree.File("MO2/mods/Mod/meta.ini");
        tree.File("MO2/mods/Mod/readme.txt");
        tree.File("MO2/mods/Mod/fomod/ModuleConfig.xml");
        tree.File("MO2/mods/Mod/docs/readme.txt");
        tree.File("MO2/mods/Mod/Root/enbseries.ini");
        tree.File("MO2/overwrite/Root/d3d11.dll");
        tree.File("MO2/overwrite/SKSE/Plugins/x.json");

        var index = DataFileIndex.Build(Mo2Source.FromInstance(ini, "P"));

        index.Files.Select(f => f.Path).ShouldBe(["meshes/a.nif", "docs/readme.txt", "SKSE/Plugins/x.json"], ignoreOrder: true);
    }

    [Fact]
    public void SkipListsComeFromTheIni()
    {
        using var tree = new TempTree();
        var ini = TestMo2.Instance(tree, "+Mod\n", "[Settings]\nskip_file_suffixes=.bak, .old\nskip_directories=@Invalid()\n");
        tree.File("MO2/mods/Mod/a.esp.bak");
        tree.File("MO2/mods/Mod/b.esp.mohidden");
        tree.File("MO2/mods/Mod/.git/HEAD");

        var index = DataFileIndex.Build(Mo2Source.FromInstance(ini, "P"));

        index.Files.Select(f => f.Path).ShouldBe(["b.esp.mohidden", ".git/HEAD"], ignoreOrder: true);
    }

    [Fact]
    public void FollowsLinksInModsButNotIntoAncestorsOrDangling()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "creating symlinks needs a privilege on Windows");
        using var tree = new TempTree();
        var ini = TestMo2.Instance(tree, "+Mod\n");
        tree.File("outside/textures/t.dds");
        tree.Dir("MO2/mods/Mod/pfx/dosdevices");
        Directory.CreateSymbolicLink(tree.Path("MO2/mods/Mod/linked"), tree.Path("outside"));
        Directory.CreateSymbolicLink(tree.Path("MO2/mods/Mod/pfx/dosdevices/z:"), "/");
        Directory.CreateSymbolicLink(tree.Path("MO2/mods/Mod/up"), tree.Path("MO2"));
        File.CreateSymbolicLink(tree.Path("MO2/mods/Mod/dangling.esp"), tree.Path("nowhere.esp"));

        var index = DataFileIndex.Build(Mo2Source.FromInstance(ini, "P"));

        index.Files.Select(f => f.Path).ShouldBe(["linked/textures/t.dds"]);
    }
}
