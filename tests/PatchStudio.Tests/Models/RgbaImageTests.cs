// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using PatchStudio.ViewModels.Models;
using Shouldly;

namespace PatchStudio.Tests.Models;

public sealed class RgbaImageTests
{
    [Fact]
    public void EachPixelHasItsBlueAndRedSwappedAndItsGreenAndAlphaKept()
    {
        byte[] bgra = [1, 2, 3, 4, 10, 20, 30, 40, 0xFF, 0x00, 0x80, 0x7F];
        var image = new DdsImage(3, 1, bgra);

        var rgba = RgbaImage.Of(image);

        (rgba.Width, rgba.Height).ShouldBe((3, 1));
        rgba.Rgba.ToArray().ShouldBe([3, 2, 1, 4, 30, 20, 10, 40, 0x80, 0x00, 0xFF, 0x7F]);
    }

    [Fact]
    public void TheDecodedPixelsAreLeftAsTheyWere()
    {
        byte[] bgra = [1, 2, 3, 4];

        RgbaImage.Of(new DdsImage(1, 1, bgra));

        bgra.ShouldBe([1, 2, 3, 4]);
    }

    [Fact]
    public void BytesPastTheLastWholePixelAreKeptAsTheyAre()
    {
        var rgba = RgbaImage.Of(new DdsImage(1, 1, new byte[] { 1, 2, 3, 4, 5, 6, 7 }));

        rgba.Rgba.ToArray().ShouldBe([3, 2, 1, 4, 5, 6, 7]);
    }
}
