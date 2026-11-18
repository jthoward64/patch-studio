// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ColumnFitTests
{
    private static readonly (string, double)[] Columns = [("Name", 160), ("Flag", 28), ("Changes", 120), ("EditorId", 120)];

    [Theory]
    [InlineData(100, new[] { "Name" })]
    [InlineData(200, new[] { "Name", "Flag" })]
    [InlineData(308, new[] { "Name", "Flag", "Changes" })]
    [InlineData(1000, new[] { "Name", "Flag", "Changes", "EditorId" })]
    [InlineData(0, new[] { "Name", "Flag", "Changes", "EditorId" })]
    public void KeepsTheMostWantedColumnsThatFitAndAlwaysTheFirst(double width, string[] fitting) =>
        ColumnFit.Fitting(Columns, width).ShouldBe(fitting, ignoreOrder: true);
}
