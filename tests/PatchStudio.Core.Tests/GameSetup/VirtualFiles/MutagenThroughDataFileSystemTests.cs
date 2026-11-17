// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Strings;
using PatchStudio.Core.GameSetup;
using PatchStudio.Core.GameSetup.VirtualFiles;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.VirtualFiles;

public sealed class MutagenThroughDataFileSystemTests
{
    [Fact]
    public void ReadsSkyrimStringsFromAnotherMod()
    {
        using var tree = new TempTree();
        var key = ModKey.FromFileName("Localized.esp");
        var mod = new SkyrimMod(key, SkyrimRelease.SkyrimSE) { UsingLocalization = true };
        mod.Armors.AddNew("IronCuirass").Name = "Iron Cuirass";
        var built = tree.Path("build/Localized.esp");
        tree.Dir("build");
        mod.WriteToBinary(built);
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Plugin");
        File.Copy(built, tree.Path($"{mods}/Plugin/Localized.esp"));
        foreach (var strings in Directory.GetFiles(tree.Path("build/Strings")))
        {
            tree.Dir($"{mods}/Translation/Strings");
            File.Copy(strings, tree.Path($"{mods}/Translation/Strings/{Path.GetFileName(strings)}"));
        }
        tree.Dir("game/Data");
        var fs = new DataFileSystem(GameData.Load(TestAmethyst.Profile(tree, "+Translation\n+Plugin\n")));

        using var read = SkyrimMod.CreateFromBinaryOverlay(new ModPath(key, Path.Combine(fs.DataFolder, "Localized.esp")), SkyrimRelease.SkyrimSE, Parameters(fs));

        read.Armors.ShouldHaveSingleItem().Name?.String.ShouldBe("Iron Cuirass");
    }

    [Fact]
    public void ReadsFalloutStringsFromThePluginsArchive()
    {
        using var tree = new TempTree();
        var key = ModKey.FromFileName("Localized.esp");
        var mod = new Fallout4Mod(key, Fallout4Release.Fallout4) { UsingLocalization = true };
        mod.Armors.AddNew("VaultSuit").Name = "Vault Suit";
        var built = tree.Path("build/Localized.esp");
        tree.Dir("build");
        mod.WriteToBinary(built);
        tree.Dir("game/Data");
        File.Copy(built, tree.Path("game/Data/Localized.esp"));
        TestBa2.Write(
            tree.Path("game/Data/Localized - Main.ba2"),
            [.. Directory.GetFiles(tree.Path("build/Strings")).Select(f => ("*Strings/" + Path.GetFileName(f), File.ReadAllBytes(f)))]);
        var plugins = tree.File("plugins.txt", "*Localized.esp\n");
        var fs = new DataFileSystem(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), plugins)));

        using var read = Fallout4Mod.CreateFromBinaryOverlay(new ModPath(key, Path.Combine(fs.DataFolder, "Localized.esp")), Fallout4Release.Fallout4, Parameters(fs));

        read.Armors.ShouldHaveSingleItem().Name?.String.ShouldBe("Vault Suit");
    }

    private static BinaryReadParameters Parameters(DataFileSystem fs) =>
        new() { FileSystem = fs, StringsParam = new StringsReadParameters { TargetLanguage = Language.English } };
}
