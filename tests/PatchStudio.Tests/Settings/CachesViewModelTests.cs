// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using PatchStudio.ViewModels.Settings;
using Shouldly;

namespace PatchStudio.Tests.Settings;

public sealed class CachesViewModelTests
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
    public Task ClearingForgetsTheOpenProjectsBeforeDeletingAndShowsTheFolderEmpty() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var root = tree.Path("cache");
        tree.File("cache/a/coverage.bin", new string('x', 2_500_000));
        var filesWhenForgotten = -1;
        var caches = new CachesViewModel(root, () => filesWhenForgotten = Directory.GetFiles(root, "*", SearchOption.AllDirectories).Length);
        await caches.Measured.ConfigureAwait(true);
        caches.Summary.ShouldStartWith(2.5.ToString("0.0", System.Globalization.CultureInfo.CurrentCulture) + " MB");
        caches.Summary.ShouldContain(root);

        await caches.Clear.Execute().ToTask().ConfigureAwait(true);

        filesWhenForgotten.ShouldBe(1);
        caches.Summary.ShouldStartWith(0.0.ToString("0.0", System.Globalization.CultureInfo.CurrentCulture) + " MB");
        caches.Left.ShouldBeNull();
    });

    [Fact]
    public Task FilesLeftByAClearAreCounted() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "a folder's mode keeps its files from being deleted");
        using var tree = new TempTree();
        var root = tree.Path("cache");
        tree.File("cache/locked/coverage.bin", "x");
        var locked = tree.Path("cache/locked");
        Mode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            var caches = new CachesViewModel(root, () => { });
            await caches.Clear.Execute().ToTask().ConfigureAwait(true);
            caches.Left.ShouldNotBeNull().ShouldContain("1");
        }
        finally
        {
            Mode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    });

    [Fact]
    public Task TheFolderIsMeasuredOffTheCallingThreadAndOneThatCannotBeReadShowsNoSize() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "a folder's mode keeps it from being read");
        using var tree = new TempTree();
        var root = tree.Path("cache");
        tree.File("cache/a/coverage.bin", new string('x', 2_500_000));
        tree.File("cache/locked/coverage.bin", "x");
        var locked = tree.Path("cache/locked");

        var readable = new CachesViewModel(tree.Path("cache/a"), () => { });
        readable.Summary.ShouldBeEmpty();
        await readable.Measured.ConfigureAwait(true);
        readable.Summary.ShouldStartWith(2.5.ToString("0.0", System.Globalization.CultureInfo.CurrentCulture) + " MB");

        Mode(locked, UnixFileMode.None);
        try
        {
            var caches = new CachesViewModel(root, () => { });
            await caches.Measured.ConfigureAwait(true);
            caches.Summary.ShouldBeEmpty();
        }
        finally
        {
            Mode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    });
}
