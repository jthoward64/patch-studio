// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Synthesis;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

/// <summary>The folder of links a Synthesis patcher reads as its data folder, and the versions of patchers built from a folder.</summary>
public sealed class LinkedDataTests
{
    [Fact]
    public void AFolderOfLinksThatCannotBeBuiltLeavesNothingBehindAndIsTriedAgainNextTime()
    {
        using var tree = new TempTree();
        var data = Data(tree, ("Base", "textures/a.dds"));
        var cache = tree.File("cache", "in the way");

        Should.Throw<Exception>(() => LinkedData.For(data, cache)).ShouldBeAssignableTo<IOException>();

        File.Delete(cache);
        using var links = LinkedData.For(data, cache);
        new FileInfo(Path.Combine(links.Folder, "textures", "a.dds")).LinkTarget.ShouldNotBeNull();
    }

    [Fact]
    public void AFolderOfLinksThatFailsHalfwayIsRemovedSoNoAppKeepsItHeld()
    {
        using var tree = new TempTree();
        var data = Data(tree, ("Base", "textures"), ("Other", "textures/a.dds"));
        var cache = tree.Path("cache");

        Should.Throw<Exception>(() => LinkedData.For(data, cache)).ShouldBeAssignableTo<IOException>();

        Directory.EnumerateDirectories(Path.Combine(cache, "data")).ShouldBeEmpty();
    }

    [Fact]
    public async Task AFolderOfLinksIsNotBuiltWhileAnotherAppSweepsTheFolders()
    {
        using var tree = new TempTree();
        var data = Data(tree, ("Base", "textures/a.dds"));
        var cache = tree.Path("cache");
        tree.Dir("cache/data");
        var sweeping = new FileStream(tree.Path("cache/data/.sweep"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

        var building = Task.Run(() => LinkedData.For(data, cache), TestContext.Current.CancellationToken);

        (await Task.WhenAny(building, Task.Delay(300, TestContext.Current.CancellationToken)).ConfigureAwait(true)).ShouldNotBe(building);
        await sweeping.DisposeAsync().ConfigureAwait(true);
        (await building.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken).ConfigureAwait(true)).Dispose();
    }

    [Fact]
    public void APatcherFolderDeletedAndMadeAgainHasTheVersionOfWhatItHoldsNowAndAfterEachChangeToIt()
    {
        using var tree = new TempTree();
        var folder = tree.Dir("patcher");
        tree.File("patcher/P.csproj", "<Project />");
        var first = FolderVersions.Of(folder, "P.csproj");
        FolderVersions.Of(folder, "P.csproj").ShouldBe(first);

        Directory.Delete(folder, recursive: true);
        tree.Dir("patcher");
        tree.File("patcher/P.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        Thread.Sleep(200);

        FolderVersions.Of(folder, "P.csproj").ShouldBe(PatcherBuild.Version(folder, "P.csproj"));
        FolderVersions.Of(folder, "P.csproj").ShouldNotBe(first);
        tree.File("patcher/Program.cs", "class P;");
        Thread.Sleep(200);

        FolderVersions.Of(folder, "P.csproj").ShouldBe(PatcherBuild.Version(folder, "P.csproj"));
    }

    // a profile of mods each holding one loose file, the first with the master
    private static GameData Data(TempTree tree, params (string Mod, string File)[] files)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        foreach (var (mod, file) in files)
        {
            tree.File($"{mods}/{mod}/{file}", file);
        }
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        return GameData.Load(TestAmethyst.Profile(tree, string.Concat(files.Select(f => f.Mod).Distinct().Reverse().Select(m => $"+{m}\n"))));
    }
}
