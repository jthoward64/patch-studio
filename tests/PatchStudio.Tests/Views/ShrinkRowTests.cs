// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ShrinkRowTests
{
    [Theory]
    [InlineData(100, double.PositiveInfinity)]
    [InlineData(60, double.PositiveInfinity)]
    [InlineData(50, 20)]
    [InlineData(40, 15)]
    [InlineData(15, 5)]
    [InlineData(0, 0)]
    public void TheWidestGiveWayFirstAndTheNarrowKeepTheirWidthWhileTheyFit(double room, double widest) =>
        ShrinkRow.Widest([30, 10, 20], room).ShouldBe(widest);

    [Fact]
    public void NothingIsCutWithoutChildren() => ShrinkRow.Widest([], 10).ShouldBe(double.PositiveInfinity);
}
