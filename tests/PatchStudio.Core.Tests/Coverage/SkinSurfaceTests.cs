// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Coverage;
using Shouldly;

namespace PatchStudio.Core.Tests.Coverage;

public sealed class SkinSurfaceTests
{
    [Fact]
    public void RaysStartOnTheSkinFramedOnItsNormal()
    {
        var located = new SkinSurface(Samples: 10, Inset: 0.5f).Locate(new Wearer(_ => null, [Skin("Body", 10)]), 0.5f);

        located.ShouldNotBeNull();
        located.Starts.Count.ShouldBe(10);
        located.Starts.ShouldAllBe(s => s.Axis == -Vector3.UnitY && s.Point.Y == 0);
        located.Inset.ShouldBe(0.5f);
    }

    [Fact]
    public void SamplesAreSpreadByAreaOverTheLargestShape()
    {
        // two triangles of equal area, so half the samples land in each
        var located = new SkinSurface(Samples: 4, Inset: 0).Locate(new Wearer(_ => null, [Skin("Hands", 1), Skin("Body", 10)]), 0.5f)!;

        located.Starts.Count(s => s.Point.X > s.Point.Z).ShouldBe(2);
        located.Starts.ShouldAllBe(s => MathF.Abs(s.Point.X) > 1);
    }

    [Fact]
    public void NoSkinIsNoOrigin() => new SkinSurface(Samples: 100, Inset: 0).Locate(new Wearer(_ => null, []), 0.5f).ShouldBeNull();

    [Theory]
    [InlineData(0, -1, 0)]
    [InlineData(0, 0, 1)]
    [InlineData(1, 0, 0)]
    public void AnElevationOfNinetyCastsStraightOutWhicheverWayTheSkinFaces(float x, float y, float z)
    {
        var normal = new Vector3(x, y, z);

        var rays = CoverageRays.For(new CoverageCheck(new BodyPoint(BodyRegion.Skin), new Aim(Elevation: 90), new Cone()), Vector3.Zero, normal, normal: true);

        Vector3.Distance(rays[0].Direction, normal).ShouldBeLessThan(1e-5f);
    }

    // a square of skin facing -y, its half-width given
    private static MeshPart Skin(string name, float size) => new(
        name,
        new float[] { -size, 0, -size, size, 0, -size, size, 0, size, -size, 0, size },
        new float[] { 0, -1, 0, 0, -1, 0, 0, -1, 0, 0, -1, 0 },
        Array.Empty<float>(),
        new uint[] { 0, 1, 2, 0, 2, 3 },
        new NifShape(name, [], null, null, true));
}
