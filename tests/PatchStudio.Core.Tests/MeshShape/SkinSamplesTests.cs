// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

public sealed class SkinSamplesTests
{
    [Fact]
    public void RaysStartJustInsideTheSkinFramedOnItsNormal()
    {
        var origins = SkinSamples.Of([Square("Body", "Spine", new Vector3(0, -5, 0), -Vector3.UnitY, 10)], 10).In(new SkinArea(null));

        origins.ShouldNotBeNull();
        origins.Starts.Count.ShouldBe(10);
        origins.Starts.ShouldAllBe(s => s.Axis == -Vector3.UnitY && s.Point.Y == -5);
        origins.Inset.ShouldBe(1.5f);
        origins.Normal.ShouldBeTrue();
    }

    [Fact]
    public void PointsAreSpreadByAreaOverEveryShape()
    {
        var samples = SkinSamples.Of([Square("Body", "Spine", new Vector3(-20, 0, 0), Vector3.UnitY, 10), Square("Hands", "Hand", new Vector3(20, 0, 0), Vector3.UnitY, 10)], 8);

        samples.In(new SkinArea(BodyPart.Belly))!.Starts.Count.ShouldBe(4);
        samples.In(new SkinArea(BodyPart.Forearm))!.Starts.Count.ShouldBe(4);
    }

    [Fact]
    public void AnAreaIsItsPartFacingAndSide()
    {
        var samples = SkinSamples.Of(
        [
            Square("L", "L Breast01", new Vector3(-5, 5, 0), Vector3.UnitY, 2),
            Square("R", "R Breast01", new Vector3(5, 5, 0), Vector3.UnitY, 2),
            Square("Under", "L Breast01", new Vector3(-5, 5, -3), -Vector3.UnitZ, 2),
            Square("Back", "Spine2", new Vector3(0, -5, 0), -Vector3.UnitY, 2),
        ], 40);

        samples.In(new SkinArea(BodyPart.Breast))!.Starts.Count.ShouldBe(30);
        samples.In(new SkinArea(BodyPart.Breast, SkinFacing.Front))!.Starts.Count.ShouldBe(20);
        samples.In(new SkinArea(BodyPart.Breast, SkinFacing.Down))!.Starts.ShouldAllBe(s => s.Point.Z == -3);
        samples.In(new SkinArea(BodyPart.Breast, SkinFacing.Front, BodySide.Left))!.Starts.ShouldAllBe(s => s.Point.X < 0);
        samples.In(new SkinArea(BodyPart.Chest, SkinFacing.Back))!.Starts.Count.ShouldBe(10);
        samples.In(new SkinArea(BodyPart.Chest, SkinFacing.Front)).ShouldBeNull();
    }

    [Fact]
    public void FromAndToPickABandDownThePart()
    {
        // a thigh facing out on the left; its two triangles' centres sit at the top and the bottom of it
        var samples = SkinSamples.Of([Square("Thigh", "L Thigh", new Vector3(-10, 0, 40), -Vector3.UnitX, 20)], 100);

        var low = samples.In(new SkinArea(BodyPart.Thigh, From: 0.8f))!.Starts;
        var high = samples.In(new SkinArea(BodyPart.Thigh, SkinFacing.Out, To: 0.2f))!.Starts;
        low.Count.ShouldBe(50);
        high.Count.ShouldBe(50);
        high.Min(s => s.Point.Z).ShouldBeGreaterThan(low.Max(s => s.Point.Z));
    }

    [Fact]
    public void VertexNormalsTurnAFaceWoundTheOtherWay()
    {
        var square = Square("Body", "Spine", Vector3.Zero, Vector3.UnitY, 5);
        var reversed = square with { Indices = new uint[] { 0, 2, 1, 0, 3, 2 } };

        SkinSamples.Of([reversed], 4).In(new SkinArea(null))!.Starts.ShouldAllBe(s => s.Axis == Vector3.UnitY);
    }

    [Fact]
    public void BodiesWithoutButtBonesStandInThePelvisFacingBack()
    {
        var samples = SkinSamples.Of([Square("Front", "Pelvis", new Vector3(0, 5, 0), Vector3.UnitY, 5), Square("Back", "Pelvis", new Vector3(0, -5, 0), -Vector3.UnitY, 5)], 20);

        samples.In(new SkinArea(BodyPart.Butt))!.Starts.ShouldAllBe(s => s.Axis == -Vector3.UnitY);
    }

    [Fact]
    public void BodiesWithoutBreastBonesStandInTheChestRoundItsMostForwardPoints()
    {
        var samples = SkinSamples.Of(
        [
            Square("Back", "Spine2", new Vector3(0, -6, 0), -Vector3.UnitY, 8),
            Square("LeftBust", "Spine2", new Vector3(-5, 4, 0), Vector3.UnitY, 1),
            Square("RightBust", "Spine2", new Vector3(5, 4, 0), Vector3.UnitY, 1),
            Square("LeftSide", "Spine2", new Vector3(-12, 0, 0), -Vector3.UnitX, 4),
            Square("RightSide", "Spine2", new Vector3(12, 0, 0), Vector3.UnitX, 4),
        ], 400);

        var breasts = samples.In(new SkinArea(BodyPart.Breast))!.Starts;
        breasts.ShouldNotBeEmpty();
        breasts.ShouldAllBe(s => s.Point.Y == 4);
        samples.In(new SkinArea(BodyPart.Breast, Side: BodySide.Left))!.Starts.ShouldAllBe(s => s.Point.X < 0);
        samples.In(new SkinArea(BodyPart.Chest, SkinFacing.Front)).ShouldBeNull();
        samples.In(new SkinArea(BodyPart.Chest, SkinFacing.Back)).ShouldNotBeNull();
    }

    [Fact]
    public void ATipIsTheSkinRoundThePointStandingFurthestOut()
    {
        // a breast's front, and a nub standing out of it to one side, as a nipple does
        var samples = SkinSamples.Of(
        [
            Square("Front", "L Breast01", new Vector3(-5, 3, 0), Vector3.UnitY, 4),
            Square("Nub", "L Breast01", new Vector3(-7, 5, 1), Vector3.UnitY, 0.5f),
        ], 800);

        var tip = samples.In(new SkinArea(BodyPart.Breast, SkinFacing.Front, BodySide.Left, Tip: 0.25f))!.Starts;
        tip.ShouldNotBeEmpty();
        tip.ShouldAllBe(s => s.Point.Y == 5);
    }

    [Fact]
    public void TheMiddleIsWithinAQuarterOfThePartsHalfWidthOfIt()
    {
        // buttocks 16 units wide, a strip of them 2 units wide down the middle
        var samples = SkinSamples.Of(
        [
            Square("Left", "NPC L Butt", new Vector3(-5, -5, 0), -Vector3.UnitY, 3),
            Square("Right", "NPC R Butt", new Vector3(5, -5, 0), -Vector3.UnitY, 3),
            Square("Cleft", "NPC L Butt", new Vector3(0, -4, 0), -Vector3.UnitY, 1),
        ], 400);

        var middle = samples.In(new SkinArea(BodyPart.Butt, SkinFacing.Back, BodySide.Middle))!.Starts;
        middle.ShouldNotBeEmpty();
        middle.ShouldAllBe(s => s.Point.Y == -4);
    }

    [Fact]
    public void NoSkinIsNoOrigin() => SkinSamples.Of([], 100).In(new SkinArea(null)).ShouldBeNull();

    [Theory]
    [InlineData("NPC L Breast01", BodyPart.Breast)]
    [InlineData("Breast_CBP_L_01", BodyPart.Breast)]
    [InlineData("NPC L Butt", BodyPart.Butt)]
    [InlineData("VaginaB1", BodyPart.Groin)]
    [InlineData("NPC L Thigh [LThg]", BodyPart.Thigh)]
    [InlineData("LLeg_Calf", BodyPart.Calf)]
    [InlineData("RLeg_Foot", BodyPart.Foot)]
    [InlineData("NPC R UpperArm [RUar]", BodyPart.UpperArm)]
    [InlineData("LArm_ForeArm1", BodyPart.Forearm)]
    [InlineData("NPC L Clavicle [LClv]", BodyPart.Shoulder)]
    [InlineData("Neck", BodyPart.Neck)]
    [InlineData("SPINE2", BodyPart.Chest)]
    [InlineData("Chest", BodyPart.Chest)]
    [InlineData("NPC Spine1 [Spn1]", BodyPart.Belly)]
    [InlineData("NPC Pelvis [Pelv]", BodyPart.Pelvis)]
    [InlineData("Root", null)]
    public void BonesNameTheirPart(string bone, BodyPart? part) => SkinSamples.PartOf(bone).ShouldBe(part);

    // a square of skin weighted to one bone, centred on a point and facing along an axis, its half-width given
    private static MeshPart Square(string name, string bone, Vector3 centre, Vector3 facing, float size)
    {
        var u = MathF.Abs(facing.Z) > 0.5f ? Vector3.UnitX : Vector3.UnitZ;
        var v = Vector3.Cross(facing, u);
        Vector3[] corners = [centre - (u * size) - (v * size), centre + (u * size) - (v * size), centre + (u * size) + (v * size), centre - (u * size) + (v * size)];
        return new MeshPart(
            name,
            corners.SelectMany(c => new[] { c.X, c.Y, c.Z }).ToArray(),
            Enumerable.Repeat(facing, 4).SelectMany(n => new[] { n.X, n.Y, n.Z }).ToArray(),
            Array.Empty<float>(),
            new uint[] { 0, 1, 2, 0, 2, 3 },
            new NifShape(name, [], null, null, true))
        {
            Bones = [bone],
            VertexBones = new ushort[] { 0, 0, 0, 0 },
        };
    }
}
