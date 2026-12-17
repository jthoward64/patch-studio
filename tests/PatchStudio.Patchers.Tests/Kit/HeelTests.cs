// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class HeelTests
{
    private static readonly MeshShapeCheck Heel = new(new BodyPoint(BodyRegion.LeftSole, 0), new Aim(Elevation: 90), new Cone());
    private static readonly MeshShapeCheck Arch = new(new BodyPoint(BodyRegion.LeftSole, 0.5f), new Aim(Elevation: 90), new Cone());
    private static readonly MeshShapeCheck Toes = new(new BodyPoint(BodyRegion.LeftSole, 1), new Aim(Elevation: 90), new Cone());

    // the underside's height at heel, arch and toes, cast up from 25 below the ground
    [Theory]
    [InlineData(-9, -7, -9, 9)] // sunk for a framework to raise
    [InlineData(4, 4, 0, 4)] // the heel raised, the toes on the ground
    [InlineData(0, 0.3, -0.2, 0.5)] // flat
    public void AHeelIsHowFarTheShoeSinksOrItsUndersideRises(float heel, float arch, float toes, double height)
    {
        var results = new Dictionary<MeshShapeCheck, MeshShapeResult> { [Heel] = Up(Heel, 25 + heel), [Arch] = Up(Arch, 25 + arch), [Toes] = Up(Toes, 25 + toes) };

        new HeelHeight("left heel", [Heel, Arch, Toes]).Value(new MeshShapeReadings(c => results[c]))!.Value.ShouldBe(height, tolerance: 1e-4);
    }

    [Fact]
    public void ClothAboveTheFootIsNotItsSole()
    {
        // a trouser leg met past the foot's skin, at every step
        var results = new Dictionary<MeshShapeCheck, MeshShapeResult> { [Heel] = Above(Heel), [Toes] = Above(Toes) };

        new HeelHeight("left heel", [Heel, Toes]).Value(new MeshShapeReadings(c => results[c])).ShouldBeNull();
    }

    [Fact]
    public void ASoleClippingJustIntoTheFootIsStillItsSole()
    {
        var results = new Dictionary<MeshShapeCheck, MeshShapeResult> { [Heel] = Up(Heel, 25), [Toes] = Clipping(Toes) };

        new HeelHeight("left heel", [Heel, Toes]).Value(new MeshShapeReadings(c => results[c]))!.Value.ShouldBe(0.2, tolerance: 1e-4);
    }

    [Theory]
    [InlineData(false, 4.0)]
    [InlineData(true, null)]
    public void AStockingsSheerFootShapedForHeelsIsNoSole(bool sheer, double? height)
    {
        var alpha = new HitAlpha(sheer, false, 0, sheer ? 60 : null);
        MeshShapeResult At(MeshShapeCheck check, float distance) => new(check, [new(new MeshShapeRay(new Vector3(0, 0, -25), Vector3.UnitZ, 0, 50), distance, "Foot", alpha)]);
        var results = new Dictionary<MeshShapeCheck, MeshShapeResult> { [Heel] = At(Heel, 29), [Toes] = At(Toes, 25) };

        new HeelHeight("left heel", [Heel, Toes]).Value(new MeshShapeReadings(c => results[c])).ShouldBe(height);
    }

    [Fact]
    public void NoShoeIsNoHeel() =>
        new HeelHeight("left heel", [Heel, Toes]).Value(new MeshShapeReadings(c => new MeshShapeResult(c, [Hit(null)]))).ShouldBeNull();

    [Fact]
    public void AFrameworkHeelIsTheHeightGiven()
    {
        new FrameworkHeel("framework").Value(new MeshShapeReadings(_ => null!, () => 9.5f))!.Value.ShouldBe(9.5, tolerance: 1e-6);
        new FrameworkHeel("framework").Value(new MeshShapeReadings(_ => null!)).ShouldBeNull();
    }

    private static MeshShapeResult Up(MeshShapeCheck check, float distance) => new(check, [Hit(distance)]);

    private static MeshShapeResult Above(MeshShapeCheck check) =>
        new(check, [new(new MeshShapeRay(new Vector3(0, 0, -25), Vector3.UnitZ, 0, 50), 40, "Pants", new HitAlpha(false, false, 0, null), 25)]);

    // the sole met 0.2 past the foot's skin
    private static MeshShapeResult Clipping(MeshShapeCheck check) =>
        new(check, [new(new MeshShapeRay(new Vector3(0, 0, -25), Vector3.UnitZ, 0, 50), 25.2f, "Sole", new HitAlpha(false, false, 0, null), 25)]);

    private static RayHit Hit(float? distance) =>
        new(new MeshShapeRay(new Vector3(0, 0, -25), Vector3.UnitZ, 0, 50), distance, distance is null ? null : "Sole", distance is null ? null : new HitAlpha(false, false, 0, null));
}
