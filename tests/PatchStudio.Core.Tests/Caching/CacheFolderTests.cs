// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using Shouldly;

namespace PatchStudio.Core.Tests.Caching;

public sealed class CacheFolderTests
{
    // the tests that set it are skipped on Windows
    private static void Mode(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, mode);
        }
    }

    [Fact]
    public void ClearingDeletesEveryFileAndFolderKept()
    {
        using var tree = new TempTree();
        var root = tree.Path("cache");
        tree.File("cache/a/references.bin", new string('x', 1000));
        tree.File("cache/a/mesh-shape.bin", new string('x', 500));
        tree.File("cache/b/references.bin", new string('x', 24));

        CacheFolder.Size(root).ShouldBe(1524);
        CacheFolder.Clear(root).ShouldBeEmpty();

        Directory.EnumerateFileSystemEntries(root).ShouldBeEmpty();
        CacheFolder.Size(root).ShouldBe(0);
        CacheFolder.Size(tree.Path("absent")).ShouldBe(0);
        CacheFolder.Clear(tree.Path("absent")).ShouldBeEmpty();
    }

    [Fact]
    public void AFileThatCannotBeDeletedIsReportedAndTheRestAreGone()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "a folder's mode keeps its files from being deleted");
        using var tree = new TempTree();
        var root = tree.Path("cache");
        var kept = tree.File("cache/locked/mesh-shape.bin", "x");
        tree.File("cache/a/references.bin", "x");
        var locked = tree.Path("cache/locked");
        Mode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            CacheFolder.Clear(root).ShouldBe([kept]);
            Directory.Exists(tree.Path("cache/a")).ShouldBeFalse();
            File.Exists(kept).ShouldBeTrue();
        }
        finally
        {
            Mode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Fact]
    public void ALinkIsDeletedAndWhatItLeadsToIsNeitherCountedNorDeleted()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "links need a privilege there");
        using var tree = new TempTree();
        var root = tree.Path("cache");
        var outside = tree.File("outside/deep/precious.txt", new string('x', 1000));
        tree.File("cache/dyndolod/wine/system.reg", "12345");
        var drives = tree.Dir("cache/dyndolod/wine/dosdevices");
        Directory.CreateSymbolicLink(Path.Combine(drives, "z:"), tree.Path("outside"));
        Directory.CreateSymbolicLink(Path.Combine(drives, "loop"), root);
        Directory.CreateSymbolicLink(Path.Combine(drives, "gone"), tree.Path("nowhere"));
        File.CreateSymbolicLink(tree.Path("cache/precious.txt"), outside);

        CacheFolder.Size(root).ShouldBe(5);
        CacheFolder.Clear(root).ShouldBeEmpty();

        Directory.EnumerateFileSystemEntries(root).ShouldBeEmpty();
        File.ReadAllText(outside).Length.ShouldBe(1000);
    }

    [Fact]
    public void ACacheFolderThatIsItselfALinkIsCleared()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "links need a privilege there");
        using var tree = new TempTree();
        tree.File("disk/a/references.bin", "12345");
        Directory.CreateSymbolicLink(tree.Path("cache"), tree.Path("disk"));

        CacheFolder.Size(tree.Path("cache")).ShouldBe(5);
        CacheFolder.Clear(tree.Path("cache")).ShouldBeEmpty();

        Directory.EnumerateFileSystemEntries(tree.Path("disk")).ShouldBeEmpty();
    }

    [Fact]
    public void AFolderThatCannotBeReadIsReportedAndTheRestAreGone()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "a folder's mode keeps it from being read");
        using var tree = new TempTree();
        var root = tree.Path("cache");
        tree.File("cache/a/references.bin", "x");
        tree.File("cache/z/references.bin", "x");
        tree.File("cache/locked/mesh-shape.bin", "x");
        var locked = tree.Path("cache/locked");
        Mode(locked, UnixFileMode.None);
        try
        {
            CacheFolder.Clear(root).ShouldBe([locked]);
            Directory.EnumerateDirectories(root).ShouldBe([locked]);
        }
        finally
        {
            Mode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }
}
