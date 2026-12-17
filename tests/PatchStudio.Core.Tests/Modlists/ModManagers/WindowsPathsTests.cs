// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.ModManagers;

public sealed class WindowsPathsTests
{
    [Fact]
    public void ZDriveIsRootWithoutPrefix()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "host paths are Windows paths");
        WindowsPaths.ToHost(@"Z:\home\user\Games\Skyrim", null).ShouldBe("/home/user/Games/Skyrim");
    }

    [Fact]
    public void OtherDrivesNeedPrefix()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "host paths are Windows paths");
        Should.Throw<ProblemException>(() => WindowsPaths.ToHost(@"C:\Games", null)).Problem.ShouldBe(new DriveNeedsPrefix('c'));
    }

    [Fact]
    public void DrivesResolveThroughDosdevices()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "host paths are Windows paths");
        WindowsPaths.ToHost(@"C:\Games\Skyrim", "/pfx").ShouldBe("/pfx/dosdevices/c:/Games/Skyrim");
    }

    [Fact]
    public void HostPathsPassThrough()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "host paths are Windows paths");
        WindowsPaths.ToHost("/home/user/mods", "/pfx").ShouldBe("/home/user/mods");
    }

    [Fact]
    public void OnWindowsAPathIsWrittenWithBackslashes()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "host paths are not Windows paths");
        WindowsPaths.ToHost("C:/Modding/MO2/mods", null).ShouldBe(@"C:\Modding\MO2\mods");
    }

    [Fact]
    public void FindsEnclosingPrefix()
    {
        using var tree = new TempTree();
        tree.Dir("pfx/dosdevices");
        var instance = tree.Dir("pfx/drive_c/users/steamuser/AppData/Local/ModOrganizer/Skyrim");

        WindowsPaths.FindWinePrefix(instance).ShouldBe(tree.Path("pfx"));
    }

    [Fact]
    public void NoPrefixOutsideWine()
    {
        using var tree = new TempTree();
        WindowsPaths.FindWinePrefix(tree.Dir("MO2")).ShouldBeNull();
    }
}
