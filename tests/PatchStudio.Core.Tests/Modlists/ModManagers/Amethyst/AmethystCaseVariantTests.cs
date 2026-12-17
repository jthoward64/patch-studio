// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.ModManagers.Amethyst;
using PatchStudio.Core.Modlists.ModManagers.Amethyst.Routing;
using Shouldly;
using static PatchStudio.Tests.Support.TestAmethyst;

namespace PatchStudio.Core.Tests.Modlists.ModManagers.Amethyst;

/// <summary>Which of one mod's files Amethyst deploys when several go to one path.</summary>
public sealed class AmethystCaseVariantTests
{
    private const string Small = "meshes/armor/a.nif";
    private const string Capital = "Meshes/Armor/a.nif";

    [Fact]
    public void OfPathsThatDifferOnlyInCaseTheFirstListedWins()
    {
        Winner([Small, Capital]).ShouldBe(Small);
        Winner([Capital, Small]).ShouldBe(Capital);
        Winner(["textures/b.dds", "meshes/ARMOR/a.nif", Capital, "a.esp", Small]).ShouldBe("meshes/ARMOR/a.nif");
    }

    [Fact]
    public void AFileOutsideADroppedFolderWinsOverOneInside()
    {
        Winner(["Data/MESHES/ARMOR/a.nif", Small]).ShouldBe(Small);
        Winner(["Data/MESHES/ARMOR/a.nif", Small], Small).ShouldBe("Data/MESHES/ARMOR/a.nif");
    }

    [Fact]
    public void OfFilesInDroppedFoldersTheMostCapitalsInFoldersWins()
    {
        Winner(["Data/meshes/armor/A.NIF", "oblivion/Meshes/Armor/a.nif"]).ShouldBe("oblivion/Meshes/Armor/a.nif");
        Winner(["Data/meshes/armor/A.NIF", "oblivion/meshes/armor/a.nif"]).ShouldBe("Data/meshes/armor/A.NIF");
    }

    [Fact]
    public void WithTheCapitalsDisabledTheFirstLeftWins() =>
        Winner(["oblivion/meshes/armor/a.nif", "Data/Meshes/armor/a.nif", "Data/oblivion/MESHES/ARMOR/a.nif"], "Data/oblivion/MESHES/ARMOR/a.nif")
            .ShouldBe("Data/Meshes/armor/a.nif");

    [Fact]
    public void WithEveryVariantDisabledNoneIsDeployed() => Place([Small, "Data/" + Small], Small, "Data/" + Small).ShouldBeEmpty();

    [Fact]
    public void OfFilesRoutedToOnePathTheLastInLowercaseOrderWins()
    {
        const string Presets = "SKSE/Plugins/CharGen/Presets";

        var placed = Place([$"{Presets}/Z/Aen.jslot", $"{Presets}/_/aen.jslot", $"{Presets}/B/Aen.jslot"]);

        placed[^1].ShouldBe(($"{Presets}/Z/Aen.jslot", $"{Presets}/Aen.jslot"));
        placed.Count.ShouldBe(3);
    }

    [Fact]
    public void FilesAreTakenInTheOrderTheFoldersListThem()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "needs a case-sensitive file system");
        using var tree = new TempTree();
        string[] spellings = ["armor", "Armor", "ARMOR", "aRmor"];
        foreach (var (mod, folders) in new[] { ("One", spellings), ("Two", [.. spellings.Reverse()]) })
        {
            foreach (var folder in folders)
            {
                tree.File($"{Skyrim}/profiles/P/mods/{mod}/meshes/{folder}/{mod}.nif", folder);
                tree.File($"{Skyrim}/profiles/P/mods/{mod}/{folder}{mod}.esp", folder);
            }
        }

        var index = DataFileIndex.Build(Profile(tree, "+One\n+Two\n"));

        foreach (var mod in new[] { "One", "Two" })
        {
            var root = tree.Path($"{Skyrim}/profiles/P/mods/{mod}");
            index.TryGet($"meshes/armor/{mod}.nif", out var mesh).ShouldBeTrue();
            mesh.FullPath.ShouldBe(Path.Combine(Directory.EnumerateDirectories(Path.Combine(root, "meshes")).Last(), $"{mod}.nif"));
            index.TryGet($"armor{mod}.esp", out var plugin).ShouldBeTrue();
            plugin.FullPath.ShouldBe(Directory.EnumerateFiles(root).First());
        }
    }

    private static string Winner(string[] listed, params string[] excluded) =>
        Place(listed, excluded).Where(f => f.DataPath.Equals(Small, StringComparison.OrdinalIgnoreCase)).ShouldHaveSingleItem().LayerPath;

    private static List<(string LayerPath, string DataPath)> Place(string[] listed, params string[] excluded)
    {
        var files = new AmethystModFiles();
        files.Excluded.UnionWith(excluded);
        return [.. new AmethystModMap(files, AmethystRouting.Load(Skyrim, null), AmethystBlacklist.Load(null)).Place(listed)];
    }
}
