// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Shouldly;

namespace PatchStudio.Core.Tests.VirtualFolder;

public sealed class MountingTests
{
    [Fact]
    public void WhereNothingMountsTestsAreSkippedUnlessTheyHaveToRun()
    {
        Mounting.Checked(works: true, must: true).ShouldBeTrue();
        Mounting.Checked(works: false, must: false).ShouldBeFalse();
        Should.Throw<InvalidOperationException>(() => Mounting.Checked(works: false, must: true)).Message.ShouldBe(Mounting.Missing);
    }
}
