// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.VirtualFolder;
using Shouldly;

namespace PatchStudio.Tests.Localization;

/// <summary>What the user reads when a tool's data folder could not be mounted or was lost.</summary>
public sealed class MountTextTests
{
    [Fact]
    public void EachWayAMountFailsHasItsOwnWordsAndOnlyOneThatCannotBeToldShowsTheSystems()
    {
        MountText.Of(new MountException("inner") { Stopped = true }).ShouldBe(Strings.MountStopped);
        MountText.Of(new MountException("inner") { NotInstalled = true }).ShouldBe(OperatingSystem.IsWindows() ? Strings.MountMissingWinFsp : Strings.MountMissing);
        MountText.Of(new MountException("inner")).ShouldContain("inner");
    }
}
