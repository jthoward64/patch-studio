// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

public sealed class MeshShapeRaysTests
{
    private static readonly Vector3 Pelvis = new(0, 0, 70);
    private static readonly Vector3 Neck = new(0, 0, 110);

    [Fact]
    public void APointIsOneRayFromWhereAlongPutsIt()
    {
        var rays = For(new MeshShapeCheck(new BodyPoint(BodyRegion.Chest, 0.25f), new Aim(), new Cone()), Pelvis, Neck);

        rays.Count.ShouldBe(1);
        rays[0].Origin.ShouldBe(new Vector3(0, 0, 80));
        Rounded(rays[0].Direction).ShouldBe(Vector3.UnitY);
    }

    [Fact]
    public void AFanAcrossTheFrontRunsRightToLeft()
    {
        var rays = For(new MeshShapeCheck(new BodyPoint(BodyRegion.Chest), new Aim(), new Fan(90, 3)), Pelvis, Neck);

        rays.Select(r => Rounded(r.Direction)).ShouldBe([Vector3.UnitX, Vector3.UnitY, -Vector3.UnitX]);
    }

    [Fact]
    public void AFanAimedUpStaysInThePlaneOfTheBody()
    {
        var rays = For(new MeshShapeCheck(new BodyPoint(BodyRegion.Chest, 1), new Aim(Elevation: 90), new Fan(60, 5)), Pelvis, Neck);

        rays.ShouldAllBe(r => MathF.Abs(r.Direction.Y) < 1e-4f && r.Direction.Z > 0);
    }

    [Fact]
    public void TwoFansCrossAsAnX()
    {
        var rays = For(new MeshShapeCheck(new BodyPoint(BodyRegion.Chest), new Aim(), new Fan(90, 3, Fans: 2)), Pelvis, Neck);

        rays.Count.ShouldBe(6);
        rays.Skip(3).Select(r => MathF.Abs(Rounded(r.Direction).Z)).ShouldBe([1f, 0f, 1f]);
    }

    [Fact]
    public void ARingStraightDownLeansItsAngleStartingTowardTheFront()
    {
        var rays = For(new MeshShapeCheck(new BodyPoint(BodyRegion.Pelvis), new Aim(Elevation: -90), new Cone(10, 8, Ring: true)), Pelvis, Neck);

        rays.Count.ShouldBe(8);
        rays.ShouldAllBe(r => MathF.Abs(MathF.Acos(Vector3.Dot(r.Direction, -Vector3.UnitZ)) - (10 * MathF.PI / 180)) < 1e-4f);
        rays[0].Direction.Y.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void AFilledConeKeepsItsRaysWithinItsAngle()
    {
        var rays = For(new MeshShapeCheck(new BodyPoint(BodyRegion.Chest), new Aim(), new Cone(15, 20)), Pelvis, Neck);

        rays.Count.ShouldBe(20);
        rays.ShouldAllBe(r => Vector3.Dot(r.Direction, Vector3.UnitY) >= MathF.Cos(15 * MathF.PI / 180) - 1e-4f);
    }

    [Fact]
    public void NinetyDegreesIsUpOnAnArmAndLeftOnALegThatRunsDown()
    {
        var arm = For(new MeshShapeCheck(new BodyPoint(BodyRegion.LeftUpperArm), new Aim(90), new Cone()), new Vector3(-13, 0, 106), new Vector3(-30, 0, 106));
        var thigh = For(new MeshShapeCheck(new BodyPoint(BodyRegion.LeftThigh), new Aim(90), new Cone()), new Vector3(-6, 0, 69), new Vector3(-10, 0, 34));

        Rounded(arm[0].Direction).ShouldBe(Vector3.UnitZ);
        thigh[0].Direction.X.ShouldBeLessThan(0);
    }

    [Fact]
    public void AlongAForwardBoneAimZeroFollowsItAndNinetyTurnsLeft()
    {
        var (root, tip) = (new Vector3(-6, 0, 100), new Vector3(-6, 10, 100));
        var along = For(new MeshShapeCheck(new BodyPoint(BodyRegion.LeftBreast, 1), new Aim(), new Cone()), root, tip);
        var left = For(new MeshShapeCheck(new BodyPoint(BodyRegion.LeftBreast, 1), new Aim(90), new Cone()), root, tip);

        Rounded(along[0].Direction).ShouldBe(Vector3.UnitY);
        Rounded(left[0].Direction).ShouldBe(-Vector3.UnitX);
        along[0].Origin.ShouldBe(tip);
    }

    [Fact]
    public void AnInsetRayStartsBehindItsOriginAndReachesAsFarPastIt()
    {
        var rays = MeshShapeRays.For(new MeshShapeCheck(new BodyPoint(BodyRegion.Groin), new Aim(), new Cone(), MaxDistance: 20), new Vector3(0, 5, 60), Vector3.UnitZ, 3);

        rays[0].Origin.ShouldBe(new Vector3(0, 2, 60));
        rays[0].MaxDistance.ShouldBe(23);
    }

    private static IReadOnlyList<MeshShapeRay> For(MeshShapeCheck check, Vector3 from, Vector3 to) =>
        new BonePair("from", "to").Locate(new Wearer(b => b == "from" ? from : to, []), ((BodyPoint)check.Origin).Along) is { } start ? MeshShapeRays.For(check, start.Starts[0].Point, start.Starts[0].Axis) : [];

    private static Vector3 Rounded(Vector3 v) => new(MathF.Round(v.X, 4) + 0f, MathF.Round(v.Y, 4) + 0f, MathF.Round(v.Z, 4) + 0f);
}
