// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup;

public sealed class Mo2Tests
{
    [Fact]
    public void InstanceInsideWinePrefixResolvesDrivesAndDefaults()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Wine prefixes are a Linux layout");
        using var tree = new TempTree();
        tree.Dir("pfx/dosdevices");
        File.CreateSymbolicLink(tree.Path("pfx/dosdevices/c:"), "../drive_c");
        tree.Dir("pfx/drive_c/Games/Skyrim/Data");
        var instance = "pfx/drive_c/users/steamuser/AppData/Local/ModOrganizer/Skyrim";
        var ini = tree.File(instance + "/ModOrganizer.ini", "[General]\ngamePath=@ByteArray(C:\\\\Games\\\\Skyrim)\n");
        tree.File(instance + "/profiles/Default/modlist.txt", "+Mod\n");
        tree.Dir(instance + "/mods/Mod");

        var source = DataSource.FromMo2Instance(ini, "Default");

        Directory.Exists(source.Layers[0].Root).ShouldBeTrue();
        source.Layers[0].Root.ShouldBe(tree.Path("pfx/dosdevices/c:/Games/Skyrim/Data"));
        source.Layers[1].Root.ShouldBe(tree.Path(instance + "/mods/Mod"));
        source.Layers[2].Root.ShouldBe(tree.Path(instance + "/overwrite"));
        source.PluginsFile.ShouldBe(tree.Path(instance + "/profiles/Default/plugins.txt"));
    }

    [Fact]
    public void ConfiguredDirectoriesUseBaseDir()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Z: is Wine's root mapping");
        using var tree = new TempTree();
        var z = "Z:" + tree.Root.Replace('/', '\\').Replace("\\", "\\\\", StringComparison.Ordinal);
        var ini = tree.File("MO2/ModOrganizer.ini",
            $"[General]\ngamePath=@ByteArray({z}\\\\game)\n[Settings]\nbase_directory={z}\\\\base\nmod_directory=%BASE_DIR%/staging\n");
        tree.File("base/profiles/P/modlist.txt", "+Mod\n");
        tree.Dir("base/staging/Mod");

        var source = DataSource.FromMo2Instance(ini, "P");

        source.Layers[0].Root.ShouldBe(tree.Path("game/Data"));
        source.Layers[1].Root.ShouldBe(tree.Path("base/staging/Mod"));
        source.Layers[2].Root.ShouldBe(tree.Path("base/overwrite"));
    }

    [Fact]
    public void WithoutGamePathFails()
    {
        using var tree = new TempTree();
        var ini = tree.File("MO2/ModOrganizer.ini", "[General]\ngameName=Skyrim Special Edition\n");

        Should.Throw<InvalidDataException>(() => DataSource.FromMo2Instance(ini, "Default"));
    }

    [Fact]
    public void LayersEnabledModsInPriorityOrderSkippingBackupsAndMissing()
    {
        using var tree = new TempTree();
        var ini = Instance(tree, "+High\n-Disabled\n+Mod_backup2\n+Missing\n*DLC: Dawnguard\n+low\n");
        tree.Dir("MO2/mods/High");
        tree.Dir("MO2/mods/Disabled");
        tree.Dir("MO2/mods/Mod_backup2");
        tree.Dir("MO2/mods/Low");

        var source = DataSource.FromMo2Instance(ini, "P");

        source.Layers.Select(l => (l.Kind, l.Name)).ShouldBe(
        [
            (DataLayerKind.Game, "Data"),
            (DataLayerKind.Mod, "low"),
            (DataLayerKind.Mod, "High"),
            (DataLayerKind.Overwrite, "overwrite"),
        ]);
        source.Layers[1].Root.ShouldBe(tree.Path("MO2/mods/Low"));
    }

    [Fact]
    public void HidesSkippedSuffixesDirectoriesAndManagerFiles()
    {
        using var tree = new TempTree();
        var ini = Instance(tree, "+Mod\n");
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

        var index = DataFileIndex.Build(DataSource.FromMo2Instance(ini, "P"));

        index.Files.Select(f => f.Path).ShouldBe(["meshes/a.nif", "docs/readme.txt", "SKSE/Plugins/x.json"], ignoreOrder: true);
    }

    [Fact]
    public void SkipListsComeFromTheIni()
    {
        using var tree = new TempTree();
        var ini = Instance(tree, "+Mod\n", "[Settings]\nskip_file_suffixes=.bak, .old\nskip_directories=@Invalid()\n");
        tree.File("MO2/mods/Mod/a.esp.bak");
        tree.File("MO2/mods/Mod/b.esp.mohidden");
        tree.File("MO2/mods/Mod/.git/HEAD");

        var index = DataFileIndex.Build(DataSource.FromMo2Instance(ini, "P"));

        index.Files.Select(f => f.Path).ShouldBe(["b.esp.mohidden", ".git/HEAD"], ignoreOrder: true);
    }

    [Fact]
    public void FollowsLinksInModsButNotIntoAncestorsOrDangling()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "creating symlinks needs a privilege on Windows");
        using var tree = new TempTree();
        var ini = Instance(tree, "+Mod\n");
        tree.File("outside/textures/t.dds");
        tree.Dir("MO2/mods/Mod/pfx/dosdevices");
        Directory.CreateSymbolicLink(tree.Path("MO2/mods/Mod/linked"), tree.Path("outside"));
        Directory.CreateSymbolicLink(tree.Path("MO2/mods/Mod/pfx/dosdevices/z:"), "/");
        Directory.CreateSymbolicLink(tree.Path("MO2/mods/Mod/up"), tree.Path("MO2"));
        File.CreateSymbolicLink(tree.Path("MO2/mods/Mod/dangling.esp"), tree.Path("nowhere.esp"));

        var index = DataFileIndex.Build(DataSource.FromMo2Instance(ini, "P"));

        index.Files.Select(f => f.Path).ShouldBe(["linked/textures/t.dds"]);
    }

    private static string Instance(TempTree tree, string modList, string extraIni = "")
    {
        tree.Dir("game/Data");
        tree.File("MO2/profiles/P/modlist.txt", modList);
        var z = OperatingSystem.IsWindows() ? tree.Path("game") : "Z:" + tree.Path("game").Replace('/', '\\');
        return tree.File("MO2/ModOrganizer.ini", $"[General]\ngamePath=@ByteArray({z.Replace("\\", "\\\\", StringComparison.Ordinal)})\n{extraIni}");
    }
}
