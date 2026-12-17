// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class CoverageSolidTests
{
    private static readonly MeshShapeCheck Chest = new(new SkinArea(BodyPart.Chest), new Aim(Elevation: 90), new Cone());

    [Fact]
    public void SolidIsTheShareOfRaysMeetingClothThatLeaveTheSameShapeAgain()
    {
        RayHit[] hits = [Hit(2, through: 2.5f), Hit(2, through: null), Hit(2, through: null), Hit(2, through: 3), Hit(null, through: null)];

        var solid = new CoverageSolid("chest", Chest);

        solid.Value(Readings(hits)).ShouldBe(0.5);
        solid.Describe(0.5).ShouldBe("chest 50% solid");
    }

    [Fact]
    public void NothingMetIsUnknown() => new CoverageSolid("chest", Chest).Value(Readings([Hit(null, through: null)])).ShouldBeNull();

    private static MeshShapeReadings Readings(RayHit[] hits) => new(_ => new MeshShapeResult(Chest, hits));

    private static RayHit Hit(float? distance, float? through) =>
        new(new MeshShapeRay(Vector3.Zero, Vector3.UnitY, 0, 15), distance, distance is null ? null : "Armor", null, Skin: 0.5f, Through: through);
}
