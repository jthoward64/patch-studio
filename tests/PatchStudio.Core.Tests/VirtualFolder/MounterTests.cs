// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.VirtualFolder;
using PatchStudio.VirtualFolder.Helper.Fuse;
using Shouldly;

namespace PatchStudio.Core.Tests.VirtualFolder;

/// <summary>How fusermount3 is started and found, on the system and from inside a Flatpak.</summary>
public sealed class MounterTests : IDisposable
{
    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void OnTheSystemItIsStartedItselfWithTheSocketInItsEnvironment()
    {
        var start = Mounter.Command(app: null, 7, ["-o", "auto_unmount", "--", "/cache/mounted"]);

        start.FileName.ShouldBe("fusermount3");
        start.ArgumentList.ShouldBe(["-o", "auto_unmount", "--", "/cache/mounted"]);
        start.Environment["_FUSE_COMMFD"].ShouldBe("7");
        (start.RedirectStandardInput, start.RedirectStandardOutput, start.RedirectStandardError, start.UseShellExecute).ShouldBe((true, true, true, false));
    }

    [Fact]
    public void FromAFlatpakTheHostsIsStartedByTheFlatpaksProgramThereWhichIsGivenTheSocket()
    {
        var start = Mounter.Command("/flatpak/app/files", 7, ["-o", "auto_unmount", "--", "/cache/mounted"]);

        start.FileName.ShouldBe("flatpak-spawn");
        start.ArgumentList.ShouldBe(["--host", "--directory=/", "--forward-fd=7", "/flatpak/app/files/bin/patchstudio-mounter", "7", "fusermount3", "-o", "auto_unmount", "--", "/cache/mounted"]);
        start.Environment.ContainsKey("_FUSE_COMMFD").ShouldBeFalse();
    }

    [Fact]
    public void TheSocketIsGivenUnderANumberFlatpaksHelperDoesNotReceiveItUnder()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Skip("fusermount3 runs on Linux.");
        }
        var (ours, theirs) = Native.SocketPair();
        var given = Native.Inherited(theirs);
        foreach (var socket in (int[])[ours, theirs, given])
        {
            Native.Close(socket);
        }

        given.ShouldBeGreaterThanOrEqualTo(512);
    }

    [Fact]
    public void TheHostsFolderOfTheFlatpakIsReadFromTheSandboxsDescription() =>
        Mounter.AppFolder(["[Application]", "name=dev.jthoward.PatchStudio", "[Instance]", "app-path=/home/a b/flatpak/files", "arch=x86_64"]).ShouldBe("/home/a b/flatpak/files");

    [Fact]
    public void UnmountingForwardsNoSocketEitherWay()
    {
        Mounter.Command("/flatpak/app/files", null, ["-u", "-z", "--", "/cache/mounted"]).ArgumentList.ShouldBe(["--host", "--directory=/", "fusermount3", "-u", "-z", "--", "/cache/mounted"]);
        var system = Mounter.Command(app: null, null, ["-u", "-z", "--", "/cache/mounted"]);
        system.ArgumentList.ShouldBe(["-u", "-z", "--", "/cache/mounted"]);
        system.Environment.ContainsKey("_FUSE_COMMFD").ShouldBeFalse();
    }

    [Fact]
    public void OnTheSystemItIsFoundOnThePathOnly()
    {
        var host = _tree.Dir("host");
        _tree.File("host/fusermount3");
        var path = string.Join(Path.PathSeparator, _tree.Dir("empty"), "", _tree.Dir("bin"));

        Mounter.Found(onHost: false, path, host).ShouldBeFalse();
        _tree.File("bin/fusermount3");
        Mounter.Found(onHost: false, path, host).ShouldBeTrue();
        Mounter.Found(onHost: false, null, host).ShouldBeFalse();
    }

    [Fact]
    public void FromAFlatpakItIsFoundAmongTheHostsProgramsOnly()
    {
        var host = _tree.Dir("host");
        var path = _tree.Dir("bin");
        _tree.File("bin/fusermount3");

        Mounter.Found(onHost: true, path, host).ShouldBeFalse();
        _tree.File("host/fusermount3");
        Mounter.Found(onHost: true, path, host).ShouldBeTrue();
    }
}
