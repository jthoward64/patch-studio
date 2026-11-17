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
    // out along each breast's bones; a ray from the breastbone leaves through a cleavage opening
    private static readonly CoverageCheck LeftBreast = new(new BodyPoint(BodyRegion.LeftBreast, 0.6f), new Aim(), new Cone(15, 7));
    private static readonly CoverageCheck RightBreast = new(new BodyPoint(BodyRegion.RightBreast, 0.6f), new Aim(), new Cone(15, 7));
    // straight out from the skin: all of it, the breasts' and the buttocks'
    private static readonly CoverageCheck Body = new(new BodyPoint(BodyRegion.Skin), new Aim(Elevation: 90), new Cone(), MaxDistance: 15);
    private static readonly CoverageCheck BreastSkin = new(new BodyPoint(BodyRegion.BreastSkin), new Aim(Elevation: 90), new Cone(), MaxDistance: 15);
    private static readonly CoverageCheck ButtSkin = new(new BodyPoint(BodyRegion.ButtSkin), new Aim(Elevation: 90), new Cone(), MaxDistance: 15);
    // close enough together across the rear that a thong's strip meets several and a string one or two
    private static readonly CoverageCheck RearDense = new(new BodyPoint(BodyRegion.Pelvis, 0.3f), new Aim(180, -20), new Cone(25, 31));

    // straight down from the toes: a heeled shoe stands them on tiptoe, its toes below the ground by the heel's height
    private static readonly CoverageCheck LeftToesDown = new(new BodyPoint(BodyRegion.LeftToes), new Aim(0, -90), new Cone(5, 5), MinDistance: 0, MaxDistance: 30);
    private static readonly CoverageCheck RightToesDown = new(new BodyPoint(BodyRegion.RightToes), new Aim(0, -90), new Cone(5, 5), MinDistance: 0, MaxDistance: 30);

    // SAKR tags sheerness apart from shape
    private static readonly ClothFilter Worn = new(ClothOpacity.Any);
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

    // five steps down each of thigh and calf: 0 is the hip, 0.5 the knee, 1 the ankle; opaque cloth, so stockings do not count
    private static CoverageHem Hem(Leg leg) => new(
        $"{leg.Name} leg",
        [.. Steps.Select(a => (a / 2d, AroundThigh(leg, a))), .. Steps.Select(a => (0.5 + (a / 2d), AroundCalf(leg, a)))],
        Covered: 0.5);

    private static CoverageCheck AroundThigh(Leg leg, float along) => new(new BodyPoint(leg.Thigh, along), new Aim(-leg.Inward), AroundLeg);

    private static CoverageCheck AroundCalf(Leg leg, float along) => new(new BodyPoint(leg.Calf, along), new Aim(-leg.Inward), AroundLeg);

    // see-through cloth hugging the leg
    private static readonly ClothFilter Stocking = new(ClothOpacity.SeeThrough, MaxGap: 1);

    // cloth this close to the skin all round is worn tight; over the breasts even a tight top stands a little off
    private const double Tight = 0.6;
    private const double TightOverBreasts = 1;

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
        .. Both("sakr_kwd_topTagTankTop", sex => [.. Front(sex), Covered("chest back", ChestBack), Open("left upper arm", LeftUpperArm, 0.2), Open("right upper arm", RightUpperArm, 0.2), Covered("left shoulder top", LeftShoulderTop, 0.2), Covered("right shoulder top", RightShoulderTop, 0.2)]),
        .. Both("sakr_kwd_topTagHalterTop", sex => [.. Front(sex), Open("back", BackCross, 0.3), Open("left shoulder top", LeftShoulderTop, 0.2), Open("right shoulder top", RightShoulderTop, 0.2)]),
        .. Both("sakr_kwd_topTagCropTop", sex => [.. Front(sex), Open("belly", BellyFront, 0.3)]),
        new CoverageRule("sakr_kwd_topTagSideBoob", MaleFemaleGender.Female, [.. Front(MaleFemaleGender.Female), Open("left side", ChestLeftSide, 0.3), Open("right side", ChestRightSide, 0.3)]),
        .. EitherLeg("sakr_kwd_pantsLong", (sex, leg) => [.. Pants(sex, leg), Reaches(leg, 0.85, 1)]),
        .. EitherLeg("sakr_kwd_pantsShorts", (sex, leg) => [.. Pants(sex, leg), Reaches(leg, 0.25, 0.5)]),
        .. EitherLeg("sakr_kwd_pantsHotPants", (sex, leg) => [.. Pants(sex, leg), Reaches(leg, 0, 0.15)]),
        // cover in front and none behind
        .. EitherLeg("sakr_kwd_pantsThong", (sex, leg) => [Covered("crotch", Genitals(sex)), Open("rear", Rear, 0.3), Reaches(leg, 0, 0.15)]),
        .. EitherLeg("sakr_kwd_skirtLong", (_, leg) => [.. Skirt(leg), Reaches(leg, 0.75, 1)]),
        .. EitherLeg("sakr_kwd_skirtShort", (_, leg) => [.. Skirt(leg), Reaches(leg, 0.4, 0.75)]),
        .. EitherLeg("sakr_kwd_skirtMini", (_, leg) => [.. Skirt(leg), Reaches(leg, 0.15, 0.4)]),
        .. EitherLeg("sakr_kwd_skirtMicro", (_, leg) => [.. Skirt(leg), Reaches(leg, 0, 0.15)]),
        // how much of the breasts' skin is covered, and not the belly as a top would
        new CoverageRule("sakr_kwd_braNormal", MaleFemaleGender.Female, [.. Bra(0.6, 1)]),
        new CoverageRule("sakr_kwd_braBikini", MaleFemaleGender.Female, [.. Bra(0.3, 0.6)]),
        new CoverageRule("sakr_kwd_braMicroBikini", MaleFemaleGender.Female, [.. Bra(0.05, 0.3)]),
        // the crotch covered and not the thighs or belly; then how much of the buttocks, or of a strip across them
        .. EitherLeg("sakr_kwd_pantyNormal", (sex, leg) => [.. Panty(sex, leg), Covered("buttocks", ButtSkin, 0.4, Worn)]),
        .. EitherLeg("sakr_kwd_pantyThong", (sex, leg) => [.. Panty(sex, leg), Open("buttocks", ButtSkin, 0.35, Worn), new(new CoverageShare("rear", RearDense, Worn), 0.12, 0.5)]),
        .. EitherLeg("sakr_kwd_pantyGString", (sex, leg) => [.. Panty(sex, leg), Open("buttocks", ButtSkin, 0.35, Worn), Open("rear", RearDense, 0.12, Worn)]),
        .. Both("sakr_kwd_shoesHighHeels", _ => Heels(1.5, 4)),
        .. Both("sakr_kwd_shoesKillerHeels", _ => Heels(4, double.PositiveInfinity)),
        .. EitherLeg("sakr_kwd_stockingsLong", (_, leg) => [Covered($"{leg.Name} low thigh stocking", AroundThigh(leg, 0.9f), 0.6, Stocking), Covered($"{leg.Name} calf stocking", AroundCalf(leg, 0.5f), 0.6, Stocking)]),
        .. EitherLeg("sakr_kwd_pantsTagTight", (sex, leg) => [.. Pants(sex, leg), Reaches(leg, 0.25, 1), Snug($"{leg.Name} mid thigh", AroundThigh(leg, 0.5f))]),
        .. EitherLeg("sakr_kwd_skirtTagTight", (_, leg) => [.. Skirt(leg), Reaches(leg, 0.15, 1), Snug($"{leg.Name} high thigh", AroundThigh(leg, 0.1f))]),
        .. Both("sakr_kwd_topTagTight", sex => [.. Front(sex), Covered("chest back", ChestBack), .. sex == MaleFemaleGender.Female ? [Snug("left breast", LeftBreast, TightOverBreasts), Snug("right breast", RightBreast, TightOverBreasts)] : new[] { Snug("chest front", ChestFront), Snug("chest back", ChestBack) }]),
    ];

    private static CoverageTerm[] Heels(double atLeast, double atMost) =>
        [new(new CoverageDistance("under the left toes", LeftToesDown, Worn), atLeast, atMost), new(new CoverageDistance("under the right toes", RightToesDown, Worn), atLeast, atMost)];

    private static CoverageTerm[] Bra(double atLeast, double atMost) =>
        [new(new CoverageShare("breasts", BreastSkin, Worn), atLeast, atMost), Open("belly", BellyFront, 0.2, Worn), Open("body", Body, 0.25, Worn)];

    private static CoverageTerm[] Panty(MaleFemaleGender sex, Leg leg) =>
        [Covered("crotch", Genitals(sex), cloth: Worn), Open($"{leg.Name} high thigh", AroundThigh(leg, 0.1f), 0.3, Worn), Open("belly", BellyFront, 0.2, Worn), Open("body", Body, 0.25, Worn)];

    // the breasts, or a man's chest
    private static CoverageTerm[] Front(MaleFemaleGender sex) =>
        sex == MaleFemaleGender.Female ? [Covered("left breast", LeftBreast, 0.5), Covered("right breast", RightBreast, 0.5)] : [Covered("chest front", ChestFront)];

    private static CoverageCheck Genitals(MaleFemaleGender sex) => sex == MaleFemaleGender.Male ? MaleCrotch : Crotch;

    // the crotch, rear and hips, and a trouser leg's inner wall close by
    private static CoverageTerm[] Pants(MaleFemaleGender sex, Leg leg) =>
        [Covered("crotch", Genitals(sex)), Covered("rear", Rear), Covered("between thighs", BetweenThighs), Covered("left hip", LeftHip), Covered("right hip", RightHip), Covered($"{leg.Name} inner thigh", InnerThigh(leg), 0.6)];

    // round the hips and hanging clear of the inner thigh
    private static CoverageTerm[] Skirt(Leg leg) => [Covered("left hip", LeftHip), Covered("right hip", RightHip), Open($"{leg.Name} inner thigh", InnerThigh(leg), 0.3)];

    private static CoverageTerm Reaches(Leg leg, double atLeast, double atMost) => new(Hem(leg), atLeast, atMost);

    private static CoverageTerm Snug(string name, CoverageCheck check, double atMost = Tight) => new(new CoverageGap(name, check), AtMost: atMost);

    private static CoverageTerm Covered(string name, CoverageCheck check, double atLeast = 0.8, ClothFilter? cloth = null) => new(new CoverageShare(name, check, cloth), AtLeast: atLeast);

    private static CoverageTerm Open(string name, CoverageCheck check, double atMost, ClothFilter? cloth = null) => new(new CoverageShare(name, check, cloth), AtMost: atMost);

    // either leg decides; the other's measurements are given beside it, so a mismatch shows
    private static IEnumerable<CoverageRule> EitherLeg(string keyword, Func<MaleFemaleGender, Leg, CoverageTerm[]> terms) =>
        from pair in new[] { (Measured: Left, Other: Right), (Measured: Right, Other: Left) }
        from sex in new[] { MaleFemaleGender.Female, MaleFemaleGender.Male }
        select new CoverageRule(sex == MaleFemaleGender.Male ? keyword + "_MALE" : keyword, sex, terms(sex, pair.Measured), Reported: terms(sex, pair.Other));

    // SAKR's male keywords end in _MALE
    private static IEnumerable<CoverageRule> Both(string keyword, Func<MaleFemaleGender, CoverageTerm[]> terms) =>
    [
        new CoverageRule(keyword, MaleFemaleGender.Female, terms(MaleFemaleGender.Female)),
        new CoverageRule(keyword + "_MALE", MaleFemaleGender.Male, terms(MaleFemaleGender.Male)),
    ];

    // the inward aim points toward the other leg: the body's right from the left leg, its left from the right
    private sealed record Leg(string Name, BodyRegion Thigh, BodyRegion Calf, float Inward);
}
