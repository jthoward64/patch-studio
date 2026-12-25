// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class OverflowRowTests
{
    [Theory]
    [InlineData(double.PositiveInfinity, 3)]
    [InlineData(60, 3)]
    [InlineData(59, 2)]
    [InlineData(40, 2)]
    [InlineData(39, 1)]
    [InlineData(5, 1)]
    public void AsManyAsFitShowAndTheFirstAlways(double room, int fitting) => OverflowRow.Fitting([30, 10, 20], room).ShouldBe(fitting);

    [Fact]
    public void NothingFitsWithoutChildren() => OverflowRow.Fitting([], 10).ShouldBe(0);
}
