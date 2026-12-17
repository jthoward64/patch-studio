// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;
using System.Numerics;
using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

public sealed class MeshShapeCasterTests
{
    private static readonly MeshShapeRay Forward = new(Vector3.Zero, Vector3.UnitY, 3, 40);

    [Fact]
    public void FindsTheSurfaceInFrontAtItsDistance()
    {
        var hit = new MeshShapeCaster([Wall("Cloth", 10)], _ => null).Cast(Forward);

        hit.Blocked.ShouldBeTrue();
        hit.Distance!.Value.ShouldBe(10, 0.001);
        hit.Shape.ShouldBe("Cloth");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(50)]
    [InlineData(-10)]
    public void IgnoresSurfacesOutOfRangeOrBehind(float at) =>
        new MeshShapeCaster([Wall("Cloth", at)], _ => null).Cast(Forward).Blocked.ShouldBeFalse();

    [Fact]
    public void TheWearersSkinIsNotCover() =>
        new MeshShapeCaster([Wall("Body", 10, skin: true)], _ => null).Cast(Forward).Blocked.ShouldBeFalse();

    [Fact]
    public void TheNearestSurfaceIsTheOneMet()
    {
        new MeshShapeCaster([Wall("Cloak", 20), Wall("Shirt", 8)], _ => null).Cast(Forward).Shape.ShouldBe("Shirt");
        new MeshShapeCaster([Wall("Shirt", 8), Wall("Cloak", 20)], _ => null).Cast(Forward).Shape.ShouldBe("Shirt");
    }

    [Fact]
    public void OfSurfacesAtTheSameDistanceTheFirstShapesIsMet()
    {
        new MeshShapeCaster([Wall("Lining", 8), Wall("Lace", 8)], _ => null).Cast(Forward).Shape.ShouldBe("Lining");
        new MeshShapeCaster([Wall("Lace", 8), Wall("Lining", 8)], _ => null).Cast(Forward).Shape.ShouldBe("Lace");
    }

    [Fact]
    public void WhereTheRayCrossesTheSkinIsGivenBesideTheCloth()
    {
        var hit = new MeshShapeCaster([Wall("Shirt", 8), Wall("Body", 7.5f, skin: true)], _ => null).Cast(Forward);

        hit.Distance.ShouldBe(8);
        hit.Skin.ShouldBe(7.5f);
    }

    [Fact]
    public void ARayReachingPastTheSkinPassesClothLyingOnItToClothHangingOff()
    {
        List<MeshPart> worn = [Wall("Body", 4, skin: true), Wall("Panties", 4.5f), Wall("Skirt", 12)];

        new MeshShapeCaster(worn, _ => null).Cast(Forward with { MinDistance = 0 }).Shape.ShouldBe("Panties");
        new MeshShapeCaster(worn, _ => null).Cast(Forward with { MinDistance = 0, PastSkin = 1.5f }).Shape.ShouldBe("Skirt");
    }

    [Fact]
    public void ARayReachingPastTheSkinPassesClothOnSkinItMeetsFurtherOn()
    {
        // leaving the body at 4, then grazing a thigh at 10 under a stocking
        List<MeshPart> worn = [Wall("Body", 4, skin: true), Wall("Thigh", 10, skin: true), Wall("Stocking", 10.5f), Wall("Skirt", 20)];

        var hit = new MeshShapeCaster(worn, _ => null).Cast(Forward with { MinDistance = 0, PastSkin = 1.5f });

        hit.Shape.ShouldBe("Skirt");
        hit.Skin.ShouldBe(4);
    }

    [Fact]
    public void AnOpaqueSurfaceSaysSo() =>
        new MeshShapeCaster([Wall("Cloth", 10)], _ => null).Cast(Forward).Alpha!.Value.Opaque.ShouldBeTrue();

    [Fact]
    public void ACutOutSurfaceReportsTheTexturesAlphaWhereItWasHit()
    {
        var lace = Wall("Lace", 10, alpha: new ShapeAlpha(true, true, 128));
        var solid = new PixelAlpha(2, 2, new byte[] { 255, 255, 255, 255 });

        var hit = new MeshShapeCaster([lace], _ => solid).Cast(Forward);

        hit.Alpha.ShouldBe(new HitAlpha(true, true, 128, 255));
        hit.CutOut.ShouldBeNull();
    }

    [Fact]
    public void ARayPassesACutOutsHolesToTheFirstSurfaceDrawn()
    {
        var lace = Wall("Lace", 10, alpha: new ShapeAlpha(false, true, 128));
        var holes = new PixelAlpha(2, 2, new byte[4]);

        var alone = new MeshShapeCaster([lace], _ => holes).Cast(Forward);
        var overLining = new MeshShapeCaster([lace, Wall("Lining", 20)], _ => holes).Cast(Forward);

        alone.Blocked.ShouldBeFalse();
        alone.CutOut.ShouldBe(10);
        overLining.Shape.ShouldBe("Lining");
        overLining.Distance!.Value.ShouldBe(20, 0.001);
        overLining.CutOut.ShouldBe(10);
    }

    [Fact]
    public void ARayPassesACutOutsHolesToASurfaceAtTheSameDistance()
    {
        var lace = Wall("Lace", 10, alpha: new ShapeAlpha(false, true, 128));
        var holes = new PixelAlpha(2, 2, new byte[4]);

        var hit = new MeshShapeCaster([lace, Wall("Lining", 10)], _ => holes).Cast(Forward);

        hit.Shape.ShouldBe("Lining");
        hit.CutOut.ShouldBe(10);
    }

    [Fact]
    public void ARayPassesSheerClothToTheSolidClothBehindItAndNotesWhereItPassed()
    {
        var robe = Wall("Robe", 10, alpha: new ShapeAlpha(true, false, 0));
        var half = new PixelAlpha(2, 2, new byte[] { 128, 128, 128, 128 });

        var hit = new MeshShapeCaster([robe, Wall("Bikini", 20)], s => s.Name == "Robe" ? half : null).Cast(Forward);

        hit.Shape.ShouldBe("Bikini");
        hit.Distance!.Value.ShouldBe(20, 0.001);
        hit.Alpha!.Value.Opaque.ShouldBeTrue();
        hit.Sheer!.Value.Distance.ShouldBe(10, 0.001);
        hit.Sheer!.Value.Alpha.ShouldBe(new HitAlpha(true, false, 0, 128));
        hit.Drawn!.Value.ShouldBe(10, 0.001);
        hit.Passed!.Value.ShouldBe(10, 0.001);
    }

    [Fact]
    public void SheerClothWithNothingBehindIsDrawnButNotSolid()
    {
        var robe = Wall("Robe", 10, alpha: new ShapeAlpha(true, false, 0));

        var hit = new MeshShapeCaster([robe], _ => null).Cast(Forward);

        hit.Blocked.ShouldBeFalse();
        hit.Sheer!.Value.Alpha.Transparency.ShouldBe(0.5);
        hit.Drawn!.Value.ShouldBe(10, 0.001);
    }

    [Fact]
    public void ClothWeightedToIgnoredBonesIsPassedThrough()
    {
        var otherLeg = Wall("Trousers", 10) with { Bones = ["RLeg_Thigh"], VertexBones = new ushort[] { 0, 0, 0, 0 } };
        var caster = new MeshShapeCaster([otherLeg], _ => null);

        caster.Cast(Forward, new OtherSide(bone => bone.StartsWith("RLeg_", StringComparison.Ordinal), 0)).Blocked.ShouldBeFalse();
        caster.Cast(Forward, new OtherSide(bone => bone.StartsWith("LLeg_", StringComparison.Ordinal), 0)).Blocked.ShouldBeTrue();
        caster.Cast(Forward).Blocked.ShouldBeTrue();
        // passed through only clear of the body's middle: the wall is met at x 0
        caster.Cast(Forward, new OtherSide(bone => bone.StartsWith("RLeg_", StringComparison.Ordinal), 1)).Blocked.ShouldBeTrue();
    }

    [Fact]
    public void ClothWeightedToSwingingBonesSwings()
    {
        static bool Swings(string bone) => bone == "SkirtFront1";
        var skirt = Wall("Skirt", 10) with { Bones = ["NPC Pelvis", "SkirtFront1"], VertexBones = new ushort[] { 1, 1, 1, 0 } };
        var belt = Wall("Belt", 10) with { Bones = ["NPC Pelvis", "SkirtFront1"], VertexBones = new ushort[] { 0, 0, 1, 1 } };

        new MeshShapeCaster([skirt], _ => null, swings: Swings).Cast(Forward).Swings.ShouldBeTrue();
        new MeshShapeCaster([belt], _ => null, swings: Swings).Cast(Forward).Swings.ShouldBeFalse();
        new MeshShapeCaster([skirt], _ => null).Cast(Forward).Swings.ShouldBeFalse();
    }

    [Fact]
    public void WhetherTheFirstSurfaceDrawnSwingsIsGivenThoughItIsSheer()
    {
        static bool Swings(string bone) => bone == "SkirtFront1";
        var skirt = Wall("Skirt", 10, alpha: new ShapeAlpha(true, false, 0)) with { Bones = ["NPC Pelvis", "SkirtFront1"], VertexBones = new ushort[] { 1, 1, 1, 0 } };

        new MeshShapeCaster([skirt, Wall("Panty", 20)], _ => null, swings: Swings).Cast(Forward).Swings.ShouldBeTrue();
    }

    // a 20 by 20 square facing the ray, y units in front
    private static MeshPart Wall(string name, float y, bool skin = false, ShapeAlpha? alpha = null) => new(
        name,
        new float[] { -10, y, -10, 10, y, -10, 10, y, 10, -10, y, 10 },
        new float[] { 0, -1, 0, 0, -1, 0, 0, -1, 0, 0, -1, 0 },
        new float[] { 0, 0, 1, 0, 1, 1, 0, 1 },
        new uint[] { 0, 1, 2, 0, 2, 3 },
        new NifShape(name, ["cloth.dds"], null, alpha, skin));
}
