// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using PatchStudio.Core.Modlists;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Amethyst;

public sealed class AmethystDeploymentTests
{
    [Fact]
    public void FilesAnotherProfileDeployedFromItsOwnModsAreNotGameData()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "creating symlinks needs a privilege on Windows");
        using var tree = new TempTree();
        tree.File($"{TestAmethyst.Skyrim}/profiles/B/mods/Other/other.esp");
        tree.File($"{TestAmethyst.Skyrim}/profiles/B/overwrite/written.esp");
        tree.File($"{TestAmethyst.Skyrim}/mods/Shared/shared.esp");
        tree.File("game/Data/real.esp");
        File.CreateSymbolicLink(tree.Path("game/Data/other.esp"), tree.Path($"{TestAmethyst.Skyrim}/profiles/B/mods/Other/other.esp"));
        File.CreateSymbolicLink(tree.Path("game/Data/written.esp"), tree.Path($"{TestAmethyst.Skyrim}/profiles/B/overwrite/written.esp"));
        File.CreateSymbolicLink(tree.Path("game/Data/shared.esp"), tree.Path($"{TestAmethyst.Skyrim}/mods/Shared/shared.esp"));

        var index = DataFileIndex.Build(TestAmethyst.Profile(tree, ""));

        index.Files.Select(f => f.Path).ShouldBe(["real.esp"]);
    }

    [Fact]
    public void AHardLinkDeployedModLeftOutLeavesTheGameDataAndTheGameKeepsItsVanillaAndWrittenFiles()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "hard link counts are read on Linux");
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.File($"{mods}/Armor/Armor.esp", "armor");
        tree.File($"{mods}/Armor/Update.esm", "fixed update");
        tree.File("game/Data_Core/Skyrim.esm", "skyrim");
        tree.File("game/Data_Core/Update.esm", "update");
        tree.File("game/Data/.mm_deployed");
        HardLink(tree.Path("game/Data_Core/Skyrim.esm"), tree.Path("game/Data/Skyrim.esm"));
        HardLink(tree.Path($"{mods}/Armor/Armor.esp"), tree.Path("game/Data/Armor.esp"));
        HardLink(tree.Path($"{mods}/Armor/Update.esm"), tree.Path("game/Data/Update.esm"));
        tree.File("game/Data/SKSE/Plugins/written.json", "written");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Armor.esp\n");
        var source = TestAmethyst.Profile(tree, "+Armor\n");

        var all = DataFileIndex.Build(source);
        var without = GameData.Load(source.Excluding(["Armor"]));

        Winners(all).ShouldBe(["Armor.esp Armor", "SKSE/Plugins/written.json Data", "Skyrim.esm Data_Core", "Update.esm Armor"]);
        Winners(without.Loose).ShouldBe(["SKSE/Plugins/written.json Data", "Skyrim.esm Data_Core", "Update.esm Data_Core"]);
        without.LoadOrder.Active.Select(p => p.ModKey.FileName.String).ShouldNotContain("Armor.esp");
    }

    [Fact]
    public void AHardLinkDeployedExportIsReadFromItsModAlone()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "hard link counts are read on Linux");
        using var tree = new TempTree();
        var export = $"{TestAmethyst.Skyrim}/profiles/P/mods/PatchStudio";
        tree.File($"{export}/{ExportedMods.Marker}", "Studio.esp\n");
        tree.File($"{export}/Studio.esp", "studio");
        tree.File($"{export}/Studio_KID.ini", "kid");
        tree.Dir("game/Data_Core");
        tree.File("game/Data/.mm_deployed");
        HardLink(tree.Path($"{export}/Studio.esp"), tree.Path("game/Data/Studio.esp"));
        HardLink(tree.Path($"{export}/Studio_KID.ini"), tree.Path("game/Data/Studio_KID.ini"));

        var files = DataFileIndex.Build(TestAmethyst.Profile(tree, "+PatchStudio\n")).Files;

        files.Select(f => f.Path).ShouldBe([ExportedMods.Marker, "Studio.esp", "Studio_KID.ini"], ignoreOrder: true);
        files.ShouldAllBe(f => f.Layer.Kind == DataLayerKind.Mod);
    }

    [Fact]
    public void AGameFolderWithoutTheDeployMarkerIsReadAsItIs()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "hard link counts are read on Linux");
        using var tree = new TempTree();
        tree.File("game/Data_Core/Old.esm");
        tree.File("game/Data/Skyrim.esm");
        HardLink(tree.Path("game/Data/Skyrim.esm"), tree.Path("elsewhere.esm"));

        Winners(DataFileIndex.Build(TestAmethyst.Profile(tree, ""))).ShouldBe(["Skyrim.esm Data"]);
    }

    private static string[] Winners(DataFileIndex index) => [.. index.Files.Select(f => $"{f.Path} {f.Layer.Name}").Order(StringComparer.Ordinal)];

    private static void HardLink(string existing, string link)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        using var ln = Process.Start("ln", [existing, link]);
        ln.WaitForExit();
        ln.ExitCode.ShouldBe(0);
    }
}
