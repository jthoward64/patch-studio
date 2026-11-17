// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Coverage;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

public sealed class Fallout4CoverageTests
{
    public static TheoryData<string, string> Wearers { get; } = WearerMatrix.Of(["cbbe", "fusiongirl"], ["skeletal-adjustments", "zex"]);

    [Theory]
    [MemberData(nameof(Wearers))]
    public void OutfitsInArchivesCoverWhatTheyShouldOnEveryBodyAndSkeleton(string body, string skeleton)
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, body, skeleton);
        var coverage = new SessionCoverage(session);
        var highschool = ListedRecord.Of(session, armors[1]);
        double Share(int outfit, BodyRegion region) => Covered.Share(coverage, ListedRecord.Of(session, armors[outfit]), region);

        Covered.Skin(coverage, highschool, BodyRegion.Chest).ShouldBe(1);
        Share(1, BodyRegion.Chest).ShouldBe(1);
        Share(1, BodyRegion.Waist).ShouldBe(1);
        Share(1, BodyRegion.LeftCalf).ShouldBe(1);
        Share(1, BodyRegion.Belly).ShouldBe(0);
        Share(1, BodyRegion.LeftUpperArm).ShouldBe(0);
        Share(2, BodyRegion.LeftThigh).ShouldBe(1);
        Share(2, BodyRegion.RightCalf).ShouldBe(1);
        Share(2, BodyRegion.Chest).ShouldBe(0);
        Share(0, BodyRegion.Pelvis).ShouldBeGreaterThan(0.5);
        Share(0, BodyRegion.Chest).ShouldBe(0);
        Share(0, BodyRegion.LeftThigh).ShouldBe(0);
        Covered.Reaches(coverage, highschool, BodyRegion.LeftBreast).ShouldBe(skeleton == "zex");
    }

    [Fact]
    public void BreastsAndVulvaAreCheckedOnASkeletonWithTheirBones()
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, "cbbe", "zex");
        var coverage = new SessionCoverage(session);

        Covered.Share(coverage, ListedRecord.Of(session, armors[1]), BodyRegion.LeftBreast).ShouldBe(1);
        Covered.Share(coverage, ListedRecord.Of(session, armors[0]), BodyRegion.LeftBreast).ShouldBe(0);
        Covered.Share(coverage, ListedRecord.Of(session, armors[0]), BodyRegion.Vulva).ShouldBe(1);
    }

}
