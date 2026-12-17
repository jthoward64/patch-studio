// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

/// <summary>Shapes an armor's mesh holds that are not worn on the body: a shield lying on the ground, a physics ground plane.</summary>
public sealed class OffBodyShapesTests
{
    private static readonly Skeleton? Bones = Skeleton.Read(Open("skyrimse/skeletons/3ba/skeleton_female.nif"), "NPC Root [Root]");
    private static readonly NakedBody Body = new([.. NifGeometry.Read(Open("skyrimse/bodies/3ba/femalebody_1.nif"), _ => Bones)]);
    private static readonly ShapeBox Box = ShapeBox.Of(Body.Parts)!.Value;

    [Fact]
    public void AShieldRestingUnderTheFeetAndWiderThanTheBodyIsNotWorn()
    {
        var shield = Block("Shield", new(-24, -24, Box.Min.Z - 11), new(24, 22, Box.Min.Z + 2));
        Box.Overlaps(ShapeBox.Of([shield])!.Value).ShouldBeTrue();
        Body.Reaches(shield).ShouldBeFalse();
    }

    [Fact]
    public void AGroundPlaneBelowTheSolesIsNotWorn() =>
        Body.Reaches(Block("ColGround", new(-64, -64, Box.Min.Z - 0.01f), new(64, 64, Box.Min.Z - 0.01f))).ShouldBeFalse();

    [Fact]
    public void AHeelBelowTheSolesWithinTheFootprintIsWorn() =>
        Body.Reaches(Block("Heel", new(-16, -4, Box.Min.Z - 5.5f), new(16, 3, Box.Min.Z - 3.4f))).ShouldBeTrue();

    [Fact]
    public void AHeelReachingAHairPastTheBackOfTheBodyIsWorn() =>
        Body.Reaches(Block("Heel", new(-17.5f, Box.Min.Y - 0.07f, Box.Min.Z - 7.8f), new(17.5f, 5.8f, Box.Min.Z + 5.5f))).ShouldBeTrue();

    [Fact]
    public void ClothRoundTheBodyIsWorn()
    {
        var cuirass = NifGeometry.Read(Open("skyrimse/outfits/guard/cuirassf_1.nif"), _ => Bones);
        cuirass.ShouldNotBeEmpty();
        cuirass.ShouldAllBe(p => Body.Reaches(p));
    }

    [Fact]
    public void AnyShapeIsWornOnABodyWithNoShapes() =>
        new NakedBody([]).Reaches(Block("Shield", new(-24, -24, -11), new(24, 22, -9))).ShouldBeTrue();

    private static MemoryStream Open(string relative) => new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", relative)));

    // a box's eight corners, two triangles a face
    private static MeshPart Block(string name, Vector3 min, Vector3 max)
    {
        var positions = new float[24];
        for (var k = 0; k < 8; k++)
        {
            positions[k * 3] = (k & 1) == 0 ? min.X : max.X;
            positions[(k * 3) + 1] = (k & 2) == 0 ? min.Y : max.Y;
            positions[(k * 3) + 2] = (k & 4) == 0 ? min.Z : max.Z;
        }
        uint[] faces = [0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3];
        return new(name, positions, new float[24], new float[16], faces, new NifShape(name, ["cloth.dds"], null, null, false));
    }
}
