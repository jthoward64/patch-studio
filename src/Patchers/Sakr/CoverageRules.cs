// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Coverage;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Sakr;

/// <summary>SAKR tags that follow from what an armor covers. First guesses at checks and shares, to be tuned against real outfits.</summary>
internal static class CoverageRules
{
    private static readonly CoverageCheck ChestFront = new(new BodyPoint(BodyRegion.Chest, 0.35f), new Aim(0), new Cone(25, 9));
    private static readonly CoverageCheck ChestBack = new(new BodyPoint(BodyRegion.Chest, 0.35f), new Aim(180), new Cone(25, 9));
    private static readonly CoverageCheck BackCross = new(new BodyPoint(BodyRegion.Chest, 0.4f), new Aim(180), new Fan(35, 7, Fans: 2));
    private static readonly CoverageCheck ChestLeftSide = new(new BodyPoint(BodyRegion.Chest, 0.3f), new Aim(75), new Cone(12, 5));
    private static readonly CoverageCheck ChestRightSide = new(new BodyPoint(BodyRegion.Chest, 0.3f), new Aim(-75), new Cone(12, 5));
    private static readonly CoverageCheck BellyFront = new(new BodyPoint(BodyRegion.Belly), new Aim(0), new Cone(20, 7));
    private static readonly CoverageCheck LeftUpperArm = new(new BodyPoint(BodyRegion.LeftUpperArm), new Aim(0), new Fan(180, 13));
    private static readonly CoverageCheck RightUpperArm = new(new BodyPoint(BodyRegion.RightUpperArm), new Aim(0), new Fan(180, 13));
    // on a sideways bone azimuth 90 is up: the top of the shoulder
    private static readonly CoverageCheck LeftShoulderTop = new(new BodyPoint(BodyRegion.LeftShoulder, 0.6f), new Aim(90), new Fan(30, 5), MaxDistance: 15);
    private static readonly CoverageCheck RightShoulderTop = new(new BodyPoint(BodyRegion.RightShoulder, 0.6f), new Aim(90), new Fan(30, 5), MaxDistance: 15);
    private static readonly float[] Steps = [0.1f, 0.3f, 0.5f, 0.7f, 0.9f];

    // five steps down each of thigh and calf: 0 is the hip, 0.5 the knee, 1 the ankle
    private static CoverageHem Hem(Leg leg) => new(
        $"{leg.Name} leg",
        [
            .. Steps.Select(a => (a / 2d, new CoverageCheck(new BodyPoint(leg.Thigh, a), new Aim(-leg.Inward), AroundLeg))),
            .. Steps.Select(a => (0.5 + (a / 2d), new CoverageCheck(new BodyPoint(leg.Calf, a), new Aim(-leg.Inward), AroundLeg))),
        ],
        Covered: 0.5,
        SeeThrough: true);

    // round the leg from its outer side, short of the quarter facing the other leg: at the top of the thigh a ray that
    // way crosses into the other leg, whose cloth is not this leg's; the inner thigh check covers that side
    private static readonly Fan AroundLeg = new(135, 7);

    // toward the other leg: a trouser leg's inner wall is near, a skirt hangs beyond this
    private static CoverageCheck InnerThigh(Leg leg) => new(new BodyPoint(leg.Thigh, 0.4f), new Aim(leg.Inward), new Cone(10, 5), MaxDistance: 9);

    private static readonly CoverageCheck Rear = new(new BodyPoint(BodyRegion.Pelvis, 0.3f), new Aim(180, -20), new Cone(20, 9));
    private static readonly CoverageCheck BetweenThighs = new(new BodyPoint(BodyRegion.Pelvis, 0), new Aim(180, -70), new Cone(10, 5), MaxDistance: 20);
    private static readonly CoverageCheck LeftHip = new(new BodyPoint(BodyRegion.Pelvis, 0.3f), new Aim(90, -10), new Cone(15, 5));
    private static readonly CoverageCheck RightHip = new(new BodyPoint(BodyRegion.Pelvis, 0.3f), new Aim(-90, -10), new Cone(15, 5));
    // from each genital bone the skeleton has, or the pelvis without them; the male sit further forward
    private static readonly CoverageCheck Crotch = new(new BodyPoint(BodyRegion.Vulva), new Aim(0, -60), new Cone(15, 9), MaxDistance: 20);
    private static readonly CoverageCheck MaleCrotch = new(new BodyPoint(BodyRegion.Groin), new Aim(0, -30), new Cone(20, 9), MaxDistance: 20);

    private static readonly Leg Left = new("left", BodyRegion.LeftThigh, BodyRegion.LeftCalf, -90);
    private static readonly Leg Right = new("right", BodyRegion.RightThigh, BodyRegion.RightCalf, 90);

    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        .. Both("sakr_kwd_topTagTankTop", Covered("chest front", ChestFront), Covered("chest back", ChestBack), Open("left upper arm", LeftUpperArm, 0.2), Open("right upper arm", RightUpperArm, 0.2), Covered("left shoulder top", LeftShoulderTop, 0.2), Covered("right shoulder top", RightShoulderTop, 0.2)),
        .. Both("sakr_kwd_topTagHalterTop", Covered("chest front", ChestFront), Open("back", BackCross, 0.3), Open("left shoulder top", LeftShoulderTop, 0.2), Open("right shoulder top", RightShoulderTop, 0.2)),
        .. Both("sakr_kwd_topTagCropTop", Covered("chest front", ChestFront), Open("belly", BellyFront, 0.3)),
        new CoverageRule("sakr_kwd_topTagSideBoob", MaleFemaleGender.Female, [Covered("chest front", ChestFront, 0.7), Open("left side", ChestLeftSide, 0.3), Open("right side", ChestRightSide, 0.3)]),
        .. EitherLeg("sakr_kwd_pantsLong", (sex, leg) => [.. Pants(sex, leg), Reaches(leg, 0.85, 1)]),
        .. EitherLeg("sakr_kwd_pantsShorts", (sex, leg) => [.. Pants(sex, leg), Reaches(leg, 0.25, 0.5)]),
        .. EitherLeg("sakr_kwd_pantsHotPants", (sex, leg) => [.. Pants(sex, leg), Reaches(leg, 0, 0.15)]),
        // cover in front and none behind
        .. EitherLeg("sakr_kwd_pantsThong", (sex, leg) => [Covered("crotch", Genitals(sex)), Open("rear", Rear, 0.3), Reaches(leg, 0, 0.15)]),
        .. EitherLeg("sakr_kwd_skirtLong", (_, leg) => [.. Skirt(leg), Reaches(leg, 0.75, 1)]),
        .. EitherLeg("sakr_kwd_skirtShort", (_, leg) => [.. Skirt(leg), Reaches(leg, 0.4, 0.75)]),
        .. EitherLeg("sakr_kwd_skirtMini", (_, leg) => [.. Skirt(leg), Reaches(leg, 0.15, 0.4)]),
        .. EitherLeg("sakr_kwd_skirtMicro", (_, leg) => [.. Skirt(leg), Reaches(leg, 0, 0.15)]),
    ];

    private static CoverageCheck Genitals(MaleFemaleGender sex) => sex == MaleFemaleGender.Male ? MaleCrotch : Crotch;

    // the crotch, rear and hips, and a trouser leg's inner wall close by
    private static CoverageTerm[] Pants(MaleFemaleGender sex, Leg leg) =>
        [Covered("crotch", Genitals(sex)), Covered("rear", Rear), Covered("between thighs", BetweenThighs), Covered("left hip", LeftHip), Covered("right hip", RightHip), Covered($"{leg.Name} inner thigh", InnerThigh(leg), 0.6)];

    // round the hips and hanging clear of the inner thigh
    private static CoverageTerm[] Skirt(Leg leg) => [Covered("left hip", LeftHip), Covered("right hip", RightHip), Open($"{leg.Name} inner thigh", InnerThigh(leg), 0.3)];

    private static CoverageTerm Reaches(Leg leg, double atLeast, double atMost) => new(Hem(leg), atLeast, atMost);

    // SAKR tags a garment's shape and its sheerness apart, so see-through cloth counts
    private static CoverageTerm Covered(string name, CoverageCheck check, double atLeast = 0.8) => new(new CoverageShare(name, check, SeeThrough: true), AtLeast: atLeast);

    private static CoverageTerm Open(string name, CoverageCheck check, double atMost) => new(new CoverageShare(name, check, SeeThrough: true), AtMost: atMost);

    // either leg decides; the other's measurements are given beside it, so a mismatch shows
    private static IEnumerable<CoverageRule> EitherLeg(string keyword, Func<MaleFemaleGender, Leg, CoverageTerm[]> terms) =>
        from pair in new[] { (Measured: Left, Other: Right), (Measured: Right, Other: Left) }
        from sex in new[] { MaleFemaleGender.Female, MaleFemaleGender.Male }
        select new CoverageRule(sex == MaleFemaleGender.Male ? keyword + "_MALE" : keyword, sex, terms(sex, pair.Measured), Reported: terms(sex, pair.Other));

    // SAKR's male keywords end in _MALE
    private static IEnumerable<CoverageRule> Both(string keyword, params CoverageTerm[] terms) =>
    [
        new CoverageRule(keyword, MaleFemaleGender.Female, terms),
        new CoverageRule(keyword + "_MALE", MaleFemaleGender.Male, terms),
    ];

    // the inward aim points toward the other leg: the body's right from the left leg, its left from the right
    private sealed record Leg(string Name, BodyRegion Thigh, BodyRegion Calf, float Inward);
}
