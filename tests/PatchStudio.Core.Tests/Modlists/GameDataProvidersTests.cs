// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists;

/// <summary>Every file at a data path, not only the one the game uses.</summary>
public sealed class GameDataProvidersTests
{
    [Fact]
    public void EveryArchiveThenEveryLooseFileIsListedWithTheWinnerLast()
    {
        using var tree = new TempTree();
        tree.Dir("game/Data");
        foreach (var name in new[] { "A.esp", "B.esp" })
        {
            new Fallout4Mod(ModKey.FromFileName(name), Fallout4Release.Fallout4).WriteToBinary(tree.Path($"game/Data/{name}"));
        }
        TestBa2.Write(tree.Path("game/Data/A - Main.ba2"), [("meshes/face.nif", "a"), ("meshes/other.nif", "a")]);
        TestBa2.Write(tree.Path("game/Data/B - Main.ba2"), [("meshes/face.nif", "b")]);
        tree.File("mods/Low/meshes/face.nif", "low");
        tree.File("mods/High/Meshes/Face.nif", "high");
        tree.File("plugins.txt", "*A.esp\n*B.esp\n");
        var data = GameData.Load(new DataSource(
            GameRelease.Fallout4,
            [DataSource.GameLayer(tree.Path("game"), IdentityMap.Instance), Mod(tree, "Low"), Mod(tree, "High")],
            tree.Path("plugins.txt"),
            [],
            []));

        data.Providers("MESHES\\face.nif").Select(f => (f.Installed.Layer.Name, Path.GetFileName(f.Installed.Path))).ShouldBe(
            [("Data", "A - Main.ba2"), ("Data", "B - Main.ba2"), ("Low", "face.nif"), ("High", "Face.nif")]);
        data.Providers("meshes/face.nif")[^1].ShouldBe(data.TryGet("meshes/face.nif", out var winner) ? winner : null);
        data.Providers("meshes/other.nif").Count.ShouldBe(1);
        data.Providers("meshes/none.nif").ShouldBeEmpty();
    }

    private static DataLayer Mod(TempTree tree, string mod) => new(DataLayerKind.Mod, tree.Path($"mods/{mod}"), new ModMetadata(mod), IdentityMap.Instance);
}
