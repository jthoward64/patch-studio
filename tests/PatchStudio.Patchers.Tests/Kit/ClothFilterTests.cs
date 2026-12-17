// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class ClothFilterTests
{
    private static readonly MeshShapeCheck Thigh = new(new BodyPoint(BodyRegion.LeftThigh), new Aim(), new Fan(90, 4));

    [Fact]
    public void OpacityPicksOpaqueSeeThroughOrEither()
    {
        var (opaque, sheer) = (Hit(5, 4.8f, opaque: true), Hit(5, 4.8f, opaque: false));

        new ClothFilter().Counts(opaque).ShouldBeTrue();
        new ClothFilter().Counts(sheer).ShouldBeFalse();
        new ClothFilter(ClothOpacity.SeeThrough).Counts(opaque).ShouldBeFalse();
        new ClothFilter(ClothOpacity.SeeThrough).Counts(sheer).ShouldBeTrue();
        new ClothFilter(ClothOpacity.Any).Counts(sheer).ShouldBeTrue();
    }

    [Fact]
    public void AGapBoundsHowFarOffTheSkinClothSits()
    {
        var hugging = new ClothFilter(MaxGap: 1);

        hugging.Counts(Hit(5, 4.5f)).ShouldBeTrue();
        hugging.Counts(Hit(5, 2f)).ShouldBeFalse();
        new ClothFilter(MinGap: 1).Counts(Hit(5, 4.5f)).ShouldBeFalse();
    }

    [Fact]
    public void ClothBeforeTheSkinCountsUnlessAGapIsAsked()
    {
        new ClothFilter().Counts(Hit(4, 5)).ShouldBeTrue();
        new ClothFilter(MinGap: 0).Counts(Hit(4, 5)).ShouldBeFalse();
    }

    [Fact]
    public void BeforeTheSkinCountsOnlyClothTheRayMeetsFirstOrWhereItCrossesNoSkin()
    {
        var under = new ClothFilter(ClothOpacity.Any) { BeforeSkin = true };

        under.Counts(Hit(4, 5)).ShouldBeTrue();
        under.Counts(Hit(30, 5)).ShouldBeFalse();
        under.Counts(Hit(30, null)).ShouldBeTrue();
    }

    [Fact]
    public void WithNoSkinCrossedOnlyAFilterWithoutAGapCounts()
    {
        new ClothFilter().Counts(Hit(5, null)).ShouldBeTrue();
        new ClothFilter(MaxGap: 1).Counts(Hit(5, null)).ShouldBeFalse();
    }

    [Fact]
    public void AGapIsTheMedianOverRaysThatMeetClothBeyondTheSkin()
    {
        var result = new MeshShapeResult(Thigh, [Hit(5, 4.8f), Hit(5, 4f), Hit(5, 2f), Hit(null, 4f)]);

        new CoverageGap("thigh", Thigh).Value(new MeshShapeReadings(_ => result))!.Value.ShouldBe(1, tolerance: 1e-5);
    }

    [Fact]
    public void SwingingCountsClothThatSwingsOrWithAGapClothInItToo()
    {
        var (swings, hangs, hugs) = (Hit(5, 4.8f) with { Swings = true }, Hit(5, 2f), Hit(5, 4.8f));
        var swinging = new ClothFilter(ClothOpacity.Any) { Swinging = true };
        var hanging = swinging with { MinGap = 1.5 };

        swinging.Counts(swings).ShouldBeTrue();
        swinging.Counts(hangs).ShouldBeFalse();
        hanging.Counts(swings).ShouldBeTrue();
        hanging.Counts(hangs).ShouldBeTrue();
        hanging.Counts(hugs).ShouldBeFalse();
        hanging.Counts(Hit(null, 4.8f)).ShouldBeFalse();
    }

    [Fact]
    public void ACutOutsHolesAreSeeThroughClothAndTheSurfaceBehindIsMetAsDrawn()
    {
        var holesOnly = Hit(null, 4.8f) with { CutOut = 5 };
        var laceOverLining = Hit(6, 4.8f) with { CutOut = 5 };

        new ClothFilter().Counts(holesOnly).ShouldBeFalse();
        new ClothFilter(ClothOpacity.SeeThrough).Met(holesOnly).ShouldBe(5);
        new ClothFilter(ClothOpacity.Any).Met(holesOnly).ShouldBe(5);
        new ClothFilter().Met(laceOverLining).ShouldBe(6);
        new ClothFilter(ClothOpacity.SeeThrough).Met(laceOverLining).ShouldBe(5);
    }

    [Fact]
    public void WhatShowsThroughIsTheFirstSurfaceDrawnsAndAllThroughHolesAlone()
    {
        var result = new MeshShapeResult(Thigh, [Hit(null, 4.8f) with { CutOut = 5 }, Hit(6, 4.8f) with { CutOut = 5 }, Hit(null, 4.8f)]);

        new CoverageTransparency("thigh", Thigh).Value(new MeshShapeReadings(_ => result))!.Value.ShouldBe(0.5, tolerance: 1e-9);
    }

    [Fact]
    public void SheerClothIsSeeThroughAndTheSolidClothBehindItCovers()
    {
        var robe = new SheerLayer(5, new HitAlpha(true, false, 0, 128));
        var robeAlone = Hit(null, 4.8f) with { Sheer = robe };
        var robeOverBikini = Hit(6, 4.8f) with { Sheer = robe };

        new ClothFilter().Counts(robeAlone).ShouldBeFalse();
        new ClothFilter().Met(robeOverBikini).ShouldBe(6);
        new ClothFilter(ClothOpacity.SeeThrough).Met(robeOverBikini).ShouldBe(5);
        new ClothFilter(ClothOpacity.Any).Met(robeAlone).ShouldBe(5);
    }

    [Fact]
    public void TheGapAndWhatShowsThroughAreTheSheerClothsWhereItIsDrawnFirst()
    {
        var robe = new SheerLayer(5, new HitAlpha(true, false, 0, 0));
        var result = new MeshShapeResult(Thigh, [Hit(null, 4f) with { Sheer = robe }, Hit(6, 4f) with { Sheer = robe }]);
        var readings = new MeshShapeReadings(_ => result);

        new CoverageGap("thigh", Thigh).Value(readings)!.Value.ShouldBe(1, tolerance: 1e-5);
        new CoverageTransparency("thigh", Thigh).Value(readings)!.Value.ShouldBe(1, tolerance: 1e-9);
    }

    [Fact]
    public void MeasuresAskingTheSameClothOfTheSameCheckCountItsRaysOnce()
    {
        var result = new MeshShapeResult(Thigh, [Hit(5, 4.8f), Hit(5, 4.8f, opaque: false), Hit(null, 4.8f), Hit(5, 4.8f)]);
        var asked = 0;
        var readings = new MeshShapeReadings(_ =>
        {
            asked++;
            return result;
        });
        var seeThrough = new ClothFilter(ClothOpacity.SeeThrough);

        new CoverageShare("thigh", Thigh).Value(readings).ShouldBe(0.5);
        new CoverageHem("leg", [(0.5, Thigh)], Covered: 0.5).Value(readings).ShouldBe(0.5);
        new CoverageShare("thigh", Thigh, new ClothFilter()).Value(readings).ShouldBe(0.5);
        new CoverageShare("thigh", Thigh, seeThrough).Value(readings).ShouldBe(seeThrough.Share(result));

        asked.ShouldBe(2);
    }

    private static RayHit Hit(float? distance, float? skin, bool opaque = true) =>
        new(new MeshShapeRay(Vector3.Zero, Vector3.UnitX, 0, 40), distance, distance is null ? null : "Cloth", distance is null ? null : new HitAlpha(!opaque, false, 0, null), skin);
}
