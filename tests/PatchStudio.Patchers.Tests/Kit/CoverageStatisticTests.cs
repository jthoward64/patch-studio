// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class CoverageStatisticTests
{
    private static readonly MeshShapeCheck Thigh = BodyChecks.Skin(new SkinArea(BodyPart.Thigh, SkinFacing.Front, BodySide.Left));

    [Fact]
    public void ClothStandingOffTheSkinHangsAndTheGapsReadItsDistance()
    {
        var hanging = Read(FakeMeshShape.Result(Thigh, 0.6, gap: 4));

        hanging(ClothStatistic.Opaque).ShouldBe(0.6);
        hanging(ClothStatistic.Hanging).ShouldBe(0.6);
        hanging(ClothStatistic.OnSkin).ShouldBe(0);
        hanging(ClothStatistic.GapLow).ShouldBe(4);
        hanging(ClothStatistic.GapHigh).ShouldBe(4);
        Read(FakeMeshShape.Result(Thigh, 0.6, gap: 1))(ClothStatistic.OnSkin).ShouldBe(0.6);
    }

    [Fact]
    public void SolidClothHasAThicknessAndSheerClothIsPassedAndSeenThrough()
    {
        Read(FakeMeshShape.Result(Thigh, 1, solid: true))(ClothStatistic.Thickness).ShouldBe(0.5);
        var sheer = Read(FakeMeshShape.Result(Thigh, 0.5, sheer: 0.8));
        sheer(ClothStatistic.Sheer).ShouldBe(0.5);
        sheer(ClothStatistic.Opaque).ShouldBe(0);
        sheer(ClothStatistic.SeeThrough)!.Value.ShouldBe(0.8, 0.01);
    }

    [Fact]
    public void WithoutClothADistanceIsUnknownAndAShareIsNone()
    {
        var bare = Read(FakeMeshShape.Result(Thigh, 0, gap: 2));

        bare(ClothStatistic.Visible).ShouldBe(0);
        bare(ClothStatistic.GapMid).ShouldBeNull();
        bare(ClothStatistic.Thickness).ShouldBeNull();
    }

    private static Func<ClothStatistic, double?> Read(MeshShapeResult result) =>
        statistic => new CoverageStatistic("thigh", Thigh, statistic).Value(new MeshShapeReadings(_ => result));
}
