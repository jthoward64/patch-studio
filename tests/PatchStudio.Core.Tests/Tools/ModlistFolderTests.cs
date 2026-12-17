// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Modlists;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>A modlist's files mounted as the data folder of one run.</summary>
public sealed class ModlistFolderTests
{
    [Fact]
    public void ItHoldsTheWinningLooseFilesAndTheArchivesAndTakesWhatIsWrittenMovedAndDeletedAtItsPathInTheDataFolder()
    {
        using var tree = new TempTree();
        var data = Data(tree, ("Base", "textures/a.dds"), ("Other", "textures/a.dds"), ("Base", "textures/b.dds"), ("Base", "Base.bsa"));
        using var modlist = ModlistFolder.Mount(data, [], tree.Dir("run"), tree.Dir("written"));
        string At(string path) => Path.Combine(modlist.Folder, path);

        (File.ReadAllText(At("textures/a.dds")), File.ReadAllText(At("Base.bsa"))).ShouldBe(("Other textures/a.dds", "Base Base.bsa"));
        File.Exists(At("Base.esm")).ShouldBeTrue();
        var untouched = modlist.Changes();
        (untouched.Written.Count, untouched.Deleted.Count).ShouldBe((0, 0));

        File.Move(At("textures/b.dds"), At("moved.dds"));
        File.Delete(At("Base.bsa"));
        Directory.CreateDirectory(modlist.Folder + @"\SKSE\Plugins");
        File.WriteAllText(modlist.Folder + @"\SKSE\Plugins\joined.json", "joined");
        File.WriteAllText(At("../beside.txt"), "not in the data folder");

        File.Exists(At("textures/none.dds")).ShouldBeFalse();
        File.Exists(At("textures/none.dds?")).ShouldBeFalse();
        Directory.GetFiles(At("textures")).ShouldNotBeEmpty();
        var reads = modlist.Reads();
        (string.Join(' ', reads.Read), string.Join(' ', reads.Listed)).ShouldBe(("Base.bsa textures/a.dds", "textures"));
        reads.Missing.ShouldContain("textures/none.dds");
        reads.Missing.ShouldNotContain(m => m.EndsWith('?', StringComparison.Ordinal));

        var changes = modlist.Changes();
        changes.Deleted.ShouldBe(["Base.bsa", "textures/b.dds"]);
        changes.Written.ToDictionary(w => w.Key, w => File.ReadAllText(w.Value.Real))
            .ShouldBe(new Dictionary<string, string> { ["moved.dds"] = "Base textures/b.dds", ["SKSE/Plugins/joined.json"] = "joined" }, ignoreOrder: true);
        File.ReadAllText(data.LoosePath("Base.bsa")!).ShouldBe("Base Base.bsa");
    }

    [Fact]
    public void TheCacheNeitherCountsNorClearsTheModlistsFilesWhileItIsMountedInItAndClearsWhatIsLeftAfterwards()
    {
        using var tree = new TempTree();
        var (data, cache) = (Data(tree, ("Base", "textures/a.dds")), tree.Path("cache"));
        var modlist = ModlistFolder.Mount(data, [], tree.Dir("cache/run"), tree.Dir("written"));
        tree.File("cache/kept.json", "12345");

        CacheFolder.Size(cache).ShouldBe(5);
        CacheFolder.Clear(cache).ShouldBeEmpty();

        File.Exists(tree.Path("cache/kept.json")).ShouldBeFalse();
        File.Exists(Path.Combine(modlist.Folder, "textures/a.dds")).ShouldBeTrue();
        modlist.Dispose();
        CacheFolder.Clear(cache).ShouldBeEmpty();
        Directory.EnumerateFileSystemEntries(cache).ShouldBeEmpty();
    }

    // a profile of mods with their loose files, later ones winning, the first with the master
    private static GameData Data(TempTree tree, params (string Mod, string File)[] files)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        foreach (var (mod, file) in files)
        {
            tree.File($"{mods}/{mod}/{file}", $"{mod} {file}");
        }
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        return GameData.Load(TestAmethyst.Profile(tree, string.Concat(files.Select(f => f.Mod).Distinct().Reverse().Select(m => $"+{m}\n"))));
    }
}
