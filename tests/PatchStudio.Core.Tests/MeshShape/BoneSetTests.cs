// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Mutagen.Bethesda;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

public sealed class BoneSetTests
{
    private static readonly Dictionary<string, Vector3> Bones = new(StringComparer.Ordinal)
    {
        ["Penis_00"] = new(0, 3, 66.5f),
        ["Penis_Balls_02"] = new(0, 5.9f, 60.5f),
    };

    [Fact]
    public void RaysStartFromEachBoneTheSkeletonHasFramedUpright()
    {
        var located = new BoneSet(3, "Penis_00", "Penis_Balls_01", "Penis_Balls_02").Locate(Wearer, 0.5f);

        located.ShouldNotBeNull();
        located.Starts.ShouldBe([(Bones["Penis_00"], Vector3.UnitZ), (Bones["Penis_Balls_02"], Vector3.UnitZ)]);
        located.Inset.ShouldBe(3);
    }

    [Fact]
    public void ASkeletonWithNoneOfTheBonesHasNoOrigin() => new BoneSet(3, "Vagina_00").Locate(Wearer, 0.5f).ShouldBeNull();

    [Theory]
    [InlineData(GameCategory.Skyrim, BodyRegion.Groin, "NPC Pelvis [Pelv]")]
    [InlineData(GameCategory.Skyrim, BodyRegion.Vulva, "NPC Pelvis [Pelv]")]
    [InlineData(GameCategory.Fallout4, BodyRegion.Groin, "Pelvis")]
    [InlineData(GameCategory.Fallout4, BodyRegion.Vulva, "Pelvis")]
    public void GenitalsFallBackToThePelvis(GameCategory game, BodyRegion region, string pelvis) =>
        RegionBones.Of(game, region)[^1].ShouldBeOfType<BoneSet>().Bones.ShouldBe([pelvis]);

    private static readonly Wearer Wearer = new(name => Bones.TryGetValue(name, out var at) ? at : null, []);
}
