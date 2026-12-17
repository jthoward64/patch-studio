// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

public sealed class HitAlphaTests
{
    [Theory]
    [InlineData(false, false, null, 0)]
    [InlineData(false, true, (byte)10, 1)]
    [InlineData(false, true, (byte)200, 0)]
    [InlineData(true, false, (byte)255, 0)]
    [InlineData(true, false, (byte)51, 0.8)]
    [InlineData(true, false, null, 0.5)]
    public void TransparencyIsWhatShowsThrough(bool blended, bool tested, byte? texture, double transparency) =>
        new HitAlpha(blended, tested, 128, texture).Transparency.ShouldBe(transparency, tolerance: 1e-9);

    [Fact]
    public void ABlendedSurfaceWhoseTextureIsSolidIsOpaque() => new HitAlpha(true, false, 0, 255).Opaque.ShouldBeTrue();

    [Theory]
    [InlineData(230, true)]
    [InlineData(200, false)]
    public void BlendedClothATenthSeeThroughStillHidesWhatIsBehind(byte alpha, bool opaque) => new HitAlpha(true, false, 0, alpha).Opaque.ShouldBe(opaque);
}
