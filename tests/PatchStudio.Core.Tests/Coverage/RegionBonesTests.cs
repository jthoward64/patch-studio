// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Coverage;
using Shouldly;

namespace PatchStudio.Core.Tests.Coverage;

public sealed class RegionBonesTests
{
    [Theory]
    [InlineData(GameCategory.Skyrim, BodyRegion.LeftThigh, "NPC R Thigh [RThg]", true)]
    [InlineData(GameCategory.Skyrim, BodyRegion.LeftThigh, "R Breast01", true)]
    [InlineData(GameCategory.Skyrim, BodyRegion.LeftThigh, "NPC L Thigh [LThg]", false)]
    [InlineData(GameCategory.Skyrim, BodyRegion.RightCalf, "NPC L Calf [LClf]", true)]
    [InlineData(GameCategory.Skyrim, BodyRegion.RightCalf, "NPC Pelvis [Pelv]", false)]
    [InlineData(GameCategory.Fallout4, BodyRegion.LeftThigh, "RLeg_Thigh_skin", true)]
    [InlineData(GameCategory.Fallout4, BodyRegion.LeftUpperArm, "RArm_UpperArm", true)]
    [InlineData(GameCategory.Fallout4, BodyRegion.RightThigh, "RLeg_Thigh", false)]
    [InlineData(GameCategory.Fallout4, BodyRegion.RightThigh, "Pelvis_skin", false)]
    public void TheOtherSideIsTheOppositeLimbsBones(GameCategory game, BodyRegion region, string bone, bool other) =>
        RegionBones.OtherSide(game, region)!.Bones(bone).ShouldBe(other);

    [Fact]
    public void BreastsListTheBonePairsBodySkeletonsUse()
    {
        RegionBones.Of(GameCategory.Skyrim, BodyRegion.LeftBreast).ShouldBe([new BonePair("NPC L Breast", "NPC L Breast01"), new BonePair("L Breast00", "L Breast03")]);
        RegionBones.Of(GameCategory.Fallout4, BodyRegion.RightBreast).ShouldContain(new BonePair("Breast_R_00", "Breast_R_02"));
        RegionBones.OtherSide(GameCategory.Skyrim, BodyRegion.LeftBreast).ShouldBeNull();
    }

    [Fact]
    public void ARegionOnTheMiddleHasNoOtherSide() => RegionBones.OtherSide(GameCategory.Skyrim, BodyRegion.Chest).ShouldBeNull();
}
