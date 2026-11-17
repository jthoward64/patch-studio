// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class TestPatternTests
{
    [Fact]
    public void KeepsTheTexturesSizeAndShapeWithinTheLimit()
    {
        var full = TestPattern.Checker(64, 32);
        (full.Width, full.Height).ShouldBe((64, 32));
        full.Bgra.Length.ShouldBe(64 * 32 * 4);

        var capped = TestPattern.Checker(4096, 2048, maxSize: 1024);
        (capped.Width, capped.Height).ShouldBe((1024, 512));
    }

    [Fact]
    public void AlternatesSquaresAcrossAndDown()
    {
        var image = TestPattern.Checker(32, 32).Bgra.ToArray();
        byte Shade(int x, int y) => image[((y * 32) + x) * 4];

        Shade(0, 0).ShouldNotBe(Shade(2, 0));
        Shade(0, 0).ShouldNotBe(Shade(0, 2));
        Shade(0, 0).ShouldBe(Shade(2, 2));
    }
}
