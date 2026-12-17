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
}
