// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

public sealed class ToolCacheTests : IDisposable
{
    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void OnlyOneHoldsItAtATimeAndOneThatCannotBeMadeIsNotTakenForHeld()
    {
        using (ToolCache.Hold(_tree.Path("cache"), null).ShouldNotBeNull())
        {
            ToolCache.Hold(_tree.Path("cache"), null).ShouldBeNull();
        }
        using (ToolCache.Hold(_tree.Path("cache"), null).ShouldNotBeNull())
        {
        }

        _tree.File("file");
        Should.Throw<IOException>(() => ToolCache.Hold(_tree.Path("file/cache"), null));
    }

    // the tests that set it are skipped on Windows
    private static void Mode(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, mode);
        }
    }

    [Fact]
    public void WhatARunLeftThatCannotBeRemovedIsNotShownToTheNextAndGoesOnceItCan()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            Assert.Skip("It takes a folder its owner cannot empty.");
        }
        var held = _tree.Dir("cache/run/below/held");
        _tree.File("cache/run/below/held/a");
        Mode(held, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        using (var cache = ToolCache.Hold(_tree.Path("cache"), null).ShouldNotBeNull())
        {
            Directory.EnumerateFileSystemEntries(cache.Run("below")).ShouldBeEmpty();
            cache.Run("below").ShouldBe(cache.Run("below"));
        }

        Mode(held, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        using (ToolCache.Hold(_tree.Path("cache"), null).ShouldNotBeNull())
        {
            Directory.EnumerateDirectories(_tree.Path("cache")).ShouldBeEmpty();
        }
    }
}
