// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class HeelHeightsTests
{
    [Theory]
    [InlineData("Height=13.1", 13.1f)]
    [InlineData("height = 8.2\r\n", 8.2f)]
    [InlineData("; a comment\nHeight=11", 11f)]
    [InlineData("Height=6,5", 6.5f)]
    public void AHeightLineIsReadAsTheHighHeelsSystemReadsIt(string text, float height) =>
        HeelHeights.Height(text)!.Value.ShouldBe(height, tolerance: 1e-4f);

    [Theory]
    [InlineData("Scale=2")]
    [InlineData("SoleHeight=3")]
    [InlineData("Height=tall")]
    public void TextWithoutAHeightHasNone(string text) => HeelHeights.Height(text).ShouldBeNull();
}
