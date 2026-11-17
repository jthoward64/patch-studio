// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Core.Coverage;
using Shouldly;

namespace PatchStudio.Core.Tests.Coverage;

public sealed class CoverageRaysTests
{
    private static readonly Vector3 Pelvis = new(0, 0, 70);
    private static readonly Vector3 Neck = new(0, 0, 110);

    [Fact]
    public void AroundAnUprightBoneGoesFrontLeftBackRight()
    {
        var rays = CoverageRays.For(new CoverageCheck(BodyRegion.Chest, new Around(4), Points: 1), Pelvis, Neck);

        rays.Select(r => Rounded(r.Direction)).ShouldBe([Vector3.UnitY, -Vector3.UnitX, -Vector3.UnitY, Vector3.UnitX]);
        rays.ShouldAllBe(r => r.Origin == new Vector3(0, 0, 90));
    }

    [Fact]
    public void ABoneRunningDownwardKeepsLeftOnTheBodysLeft()
    {
        var rays = CoverageRays.For(new CoverageCheck(BodyRegion.LeftThigh, new Around(4), Points: 1), new Vector3(-6, 0, 69), new Vector3(-10, 0, 34));

        Rounded(rays[1].Direction).X.ShouldBeLessThan(0);
    }

    [Fact]
    public void AroundASidewaysBoneTurnsTowardUpAtNinetyDegrees()
    {
        var rays = CoverageRays.For(new CoverageCheck(BodyRegion.LeftUpperArm, new Around(1, 90, 90), Points: 1), new Vector3(-13, 0, 106), new Vector3(-30, 0, 106));

        Rounded(rays[0].Direction).ShouldBe(Vector3.UnitZ);
    }

    [Fact]
    public void DownLeaningRaysLeanTheirAngleFromStraightDown()
    {
        var rays = CoverageRays.For(new CoverageCheck(BodyRegion.Pelvis, new DownLeaning(10, 8), Points: 1), Pelvis, Neck);

        rays.Count.ShouldBe(8);
        rays.ShouldAllBe(r => MathF.Abs(MathF.Acos(Vector3.Dot(r.Direction, -Vector3.UnitZ)) - (10 * MathF.PI / 180)) < 1e-4f);
        rays[0].Direction.Y.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void PointsSitAtTheCentresOfEqualSectionsClearOfTheJoints()
    {
        var rays = CoverageRays.For(new CoverageCheck(BodyRegion.Chest, new Around(1), Points: 4), Pelvis, Neck);

        rays.Select(r => r.Origin.Z).ShouldBe([75f, 85f, 95f, 105f]);
    }

    private static Vector3 Rounded(Vector3 v) => new(MathF.Round(v.X, 4), MathF.Round(v.Y, 4), MathF.Round(v.Z, 4));
}
