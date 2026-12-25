// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using PatchStudio.Core.Caching;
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
        tree.File("cache/a/mesh-shape.bin", new string('x', 2_500_000));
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
        tree.File("cache/locked/mesh-shape.bin", "x");
        var locked = tree.Path("cache/locked");
        Mode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            var caches = new CachesViewModel(root, () => { });
            await caches.Measured.ConfigureAwait(true);
            await caches.Clear.Execute().ToTask().ConfigureAwait(true);
            caches.Left.ShouldNotBeNull().ShouldContain("1");
        }
        finally
        {
            Mode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    });

    [Fact]
    public Task AClearThatFailsSaysWhy() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var caches = new CachesViewModel(tree.Path("cache"), () => throw new IOException("the disk is gone"));

        await Should.ThrowAsync<IOException>(() => caches.Clear.Execute().ToTask()).ConfigureAwait(true);

        await Ui.Until(() => caches.Left is not null, "the failure to be told").ConfigureAwait(true);
        caches.Left.ShouldNotBeNull().ShouldContain("the disk is gone");
    });

    [Fact]
    public Task TheFolderIsMeasuredOffTheCallingThreadAndShownOnceMeasured() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        tree.File("cache/a/mesh-shape.bin", new string('x', 2_500_000));
        using var release = new ManualResetEventSlim();
        var measuring = 0;
        var caches = new CachesViewModel(tree.Path("cache"), () => { }, root =>
        {
            Volatile.Write(ref measuring, Environment.CurrentManagedThreadId);
            release.Wait(TimeSpan.FromSeconds(20));
            return CacheFolder.Size(root);
        });

        caches.Summary.ShouldBeEmpty();
        await Ui.Until(() => Volatile.Read(ref measuring) != 0, "the folder to be measured").ConfigureAwait(true);
        measuring.ShouldNotBe(Environment.CurrentManagedThreadId);
        caches.Summary.ShouldBeEmpty();
        release.Set();
        await caches.Measured.ConfigureAwait(true);

        caches.Summary.ShouldStartWith(2.5.ToString("0.0", System.Globalization.CultureInfo.CurrentCulture) + " MB");
    });

    [Fact]
    public Task AFolderThatCanNoLongerBeReadShowsNoSize() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "a folder's mode keeps it from being read");
        using var tree = new TempTree();
        var root = tree.Path("cache");
        tree.File("cache/locked/mesh-shape.bin", "x");
        var locked = tree.Path("cache/locked");

        var caches = new CachesViewModel(root, () => { });
        await caches.Measured.ConfigureAwait(true);
        caches.Summary.ShouldContain(root);
        Mode(locked, UnixFileMode.None);
        try
        {
            await caches.Clear.Execute().ToTask().ConfigureAwait(true);
            caches.Summary.ShouldBeEmpty();
        }
        finally
        {
            Mode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    });
}
