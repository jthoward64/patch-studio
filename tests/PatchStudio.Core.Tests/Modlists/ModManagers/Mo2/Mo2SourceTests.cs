// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.ModManagers;
using PatchStudio.Core.Modlists.ModManagers.Mo2;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Mo2;

public sealed class Mo2SourceTests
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
        var ini = tree.File(instance + "/ModOrganizer.ini", "[General]\ngameName=Skyrim Special Edition\ngamePath=@ByteArray(C:\\\\Games\\\\Skyrim)\n");
        tree.File(instance + "/profiles/Default/modlist.txt", "+Mod\n");
        tree.Dir(instance + "/mods/Mod");

        var source = Mo2Source.FromInstance(ini, "Default");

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
            $"[General]\ngameName=Skyrim Special Edition\ngamePath=@ByteArray({z}\\\\game)\n[Settings]\nbase_directory={z}\\\\base\nmod_directory=%BASE_DIR%/staging\n");
        tree.File("base/profiles/P/modlist.txt", "+Mod\n");
        tree.Dir("base/staging/Mod");

        var source = Mo2Source.FromInstance(ini, "P");

        source.Layers[0].Root.ShouldBe(tree.Path("game/Data"));
        source.Layers[1].Root.ShouldBe(tree.Path("base/staging/Mod"));
        source.Layers[2].Root.ShouldBe(tree.Path("base/overwrite"));
    }

    [Fact]
    public void WithoutGamePathFails()
    {
        using var tree = new TempTree();
        var ini = tree.File("MO2/ModOrganizer.ini", "[General]\ngameName=Skyrim Special Edition\n");

        Should.Throw<ProblemException>(() => Mo2Source.FromInstance(ini, "Default")).Problem.ShouldBe(new IniKeyMissing(ini, "gamePath"));
    }

    [Fact]
    public void LayersEnabledModsInPriorityOrderSkippingBackupsAndMissingAndKeepsDisabledOnesApart()
    {
        using var tree = new TempTree();
        var ini = TestMo2.Instance(tree, "+High\n-Disabled\n+Mod_backup2\n+Missing\n*DLC: Dawnguard\n+low\n");
        tree.Dir("MO2/mods/High");
        tree.Dir("MO2/mods/Disabled");
        tree.Dir("MO2/mods/Mod_backup2");
        tree.Dir("MO2/mods/Low");

        var source = Mo2Source.FromInstance(ini, "P");

        source.Layers.Select(l => (l.Kind, l.Name)).ShouldBe(
        [
            (DataLayerKind.Game, "Data"),
            (DataLayerKind.Mod, "low"),
            (DataLayerKind.Mod, "High"),
            (DataLayerKind.Overwrite, "overwrite"),
        ]);
        source.Layers[1].Root.ShouldBe(tree.Path("MO2/mods/Low"), TempTree.PathComparer);
        source.Disabled.Select(l => (l.Kind, l.Name)).ShouldBe([(DataLayerKind.Mod, "Disabled")]);
    }

    [Fact]
    public void KeepsAModPatchStudioExportedIntoAndKnowsTheModsFolder()
    {
        using var tree = new TempTree();
        var ini = TestMo2.Instance(tree, "+Patch\n+Armor\n");
        tree.Dir("MO2/mods/Armor");
        tree.File($"MO2/mods/Patch/{ExportedMods.Marker}", "Patch.esp\n");

        var source = Mo2Source.FromInstance(ini, "P");

        source.Mods.Select(l => l.Name).ShouldBe(["Armor", "Patch"]);
        source.ModsDirectory.ShouldBe(tree.Path("MO2/mods"));
    }

    [Fact]
    public void WhatAnExportedModHasPutAsideIsNoneOfItsFiles()
    {
        using var tree = new TempTree();
        var ini = TestMo2.Instance(tree, "+Patch\n");
        tree.File("MO2/mods/Patch/meshes/a.nif", "");
        tree.File($"MO2/mods/Patch/{DisabledBuilds.Folder}/1/meshes/b.nif", "");

        DataFileIndex.Build(Mo2Source.FromInstance(ini, "P")).Files.Select(f => f.Path).ShouldBe(["meshes/a.nif"]);
    }

    [Fact]
    public void LocalSettingsUseTheProfileInis()
    {
        using var tree = new TempTree();
        var ini = TestMo2.Instance(tree, "+Mod\n");
        tree.File("MO2/profiles/P/settings.ini", "[General]\nLocalSettings=true\n");

        Mo2Source.FromInstance(ini, "P").IniFiles.Skip(1).ShouldBe(
            [tree.Path("MO2/profiles/P/Skyrim.ini"), tree.Path("MO2/profiles/P/SkyrimCustom.ini")]);
    }
}
