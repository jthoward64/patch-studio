// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.ViewModels.Models;
using Shouldly;

namespace PatchStudio.Tests.Models;

/// <summary>Tints taken into a colour texture as Outfit Studio's shader takes them.</summary>
public sealed class ShapeTintsTests
{
    [Fact]
    public void AFaceTintBlendsInAtTwiceItsColourByItsAlphaAndAColourMultipliesFirst()
    {
        var diffuse = new RgbaImage(2, 1, new byte[] { 100, 100, 100, 255, 100, 100, 100, 255 });
        // a tint half the size, sampled where the colour texture is
        var tint = new RgbaImage(1, 1, new byte[] { 255, 128, 0, 128 });

        ShapeTints.Apply(diffuse, null, null).ShouldBeSameAs(diffuse);
        ShapeTints.Apply(diffuse, null, new Vector3(0.5f, 1, 2)).Rgba.ToArray().ShouldBe([50, 100, 200, 255, 50, 100, 200, 255]);
        // 100 * 255 * 2 / 255 = 200, half way from 100 by alpha 128: 150; green 100 * 128 * 2 / 255 = 100.4, so 100; blue to 0, half way: 50
        ShapeTints.Apply(diffuse, tint, null).Rgba.ToArray().ShouldBe([150, 100, 50, 255, 150, 100, 50, 255]);
    }
}
