// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>Checks coverage rules share, by what they look at. First guesses, to be tuned against real outfits.</summary>
public static class BodyChecks
{
    // a nipple and its areola, as a share of the way across a breast's front from its tip
    private const float NippleReach = 0.25f;

    /// <summary>Straight out from the naked body's skin, all of it: the share of it an armor covers.</summary>
    public static CoverageCheck Body { get; } = Skin(new SkinArea(null));

    /// <summary>Straight out from the breasts' skin.</summary>
    public static CoverageCheck Breasts { get; } = Skin(new SkinArea(BodyPart.Breast));

    /// <summary>Straight out from the underside of the breasts.</summary>
    public static CoverageCheck BreastUndersides { get; } = Skin(new SkinArea(BodyPart.Breast, SkinFacing.Down));

    /// <summary>Straight out from both breasts' fronts, the middle of their height.</summary>
    public static CoverageCheck BreastFronts { get; } = Skin(new SkinArea(BodyPart.Breast, SkinFacing.Front, From: 0.3f, To: 0.7f));

    /// <summary>Straight out from the breasts' outer sides, which a cup wraps and a hanging strip leaves bare.</summary>
    public static CoverageCheck BreastOuterSides { get; } = Skin(new SkinArea(BodyPart.Breast, SkinFacing.Out));

    /// <summary>Straight out from the chest's skin, front, sides and back, but not the breasts'.</summary>
    public static CoverageCheck Chest { get; } = Skin(new SkinArea(BodyPart.Chest));

    /// <summary>Straight out from the belly's skin, front, sides and back.</summary>
    public static CoverageCheck Belly { get; } = Skin(new SkinArea(BodyPart.Belly));

    /// <summary>Straight out from the buttocks' skin along the cleft between them, where a thong's strip lies.</summary>
    public static CoverageCheck ButtCleft { get; } = Skin(new SkinArea(BodyPart.Butt, SkinFacing.Back | SkinFacing.In, BodySide.Middle));

    /// <summary>Round the top of the pelvis, front, sides and back: where a string's side strings run.</summary>
    public static CoverageCheck WaistRing { get; } = Skin(new SkinArea(BodyPart.Pelvis, SkinFacing.Front | SkinFacing.Back | SkinFacing.Out, To: 0.3f));

    /// <summary>Straight out from the pelvis's back: the seat of a pair of pants.</summary>
    public static CoverageCheck Seat { get; } = Skin(new SkinArea(BodyPart.Pelvis, SkinFacing.Back));

    /// <summary>Straight out from the buttocks' upper half: covered across by hot pants, crossed only by a thong's strip.</summary>
    public static CoverageCheck ButtUpperHalf { get; } = Skin(new SkinArea(BodyPart.Butt, To: 0.5f));

    /// <summary>Straight out from the buttocks' lower half: bare under thong-cut pants, and what a curtain behind hangs over.</summary>
    public static CoverageCheck ButtLowerHalf { get; } = Skin(new SkinArea(BodyPart.Butt, From: 0.5f));

    /// <summary>Straight out from the buttocks' lower third, which hot pants leave showing.</summary>
    public static CoverageCheck ButtLow { get; } = Skin(new SkinArea(BodyPart.Butt, From: 0.66f));

    /// <summary>Straight out from the pelvis's front: a panty's front.</summary>
    public static CoverageCheck PelvisFront { get; } = Skin(new SkinArea(BodyPart.Pelvis, SkinFacing.Front));

    /// <summary>Straight out from the middle of the lower pelvis's front: what is worn in front of the crotch.</summary>
    public static CoverageCheck PelvisFrontLow { get; } = Skin(new SkinArea(BodyPart.Pelvis, SkinFacing.Front, BodySide.Middle, 0.5f, 1));

    /// <summary><see cref="PelvisFrontLow"/> past cloth lying on the skin: a flap or skirt hanging in front.</summary>
    public static CoverageCheck PelvisFrontOuter { get; } = Outer(PelvisFrontLow);

    /// <summary>Straight out from the buttocks' lower half, past cloth lying on the skin: a flap or skirt hanging behind.</summary>
    public static CoverageCheck ButtLowerHalfOuter { get; } = Outer(ButtLowerHalf);

    /// <summary>Straight out from the outer side of the left thigh's top: a skirt closes round it, a flap leaves it bare.</summary>
    public static CoverageCheck LeftOuterThigh { get; } = Skin(new SkinArea(BodyPart.Thigh, SkinFacing.Out, BodySide.Left, 0, 0.3f));

    public static CoverageCheck RightOuterThigh { get; } = Skin(new SkinArea(BodyPart.Thigh, SkinFacing.Out, BodySide.Right, 0, 0.3f));

    /// <summary>Straight out from the shoulders' skin: a sleeveless top leaves it bare.</summary>
    public static CoverageCheck Shoulders { get; } = Skin(new SkinArea(BodyPart.Shoulder));

    /// <summary>
    /// The inside of the thighs at their top, toward each other: pantyhose cover it with their gusset, stockings stop below
    /// it. Not <see cref="BetweenThighs"/>, the space under the crotch a curtain or pants close.
    /// </summary>
    public static CoverageCheck InnerThighsTop { get; } = Skin(new SkinArea(BodyPart.Thigh, SkinFacing.In, To: 0.3f)) with { MaxDistance = 9 };

    /// <summary>Straight out from the breasts' outer sides, toward the arms.</summary>
    public static CoverageCheck BreastSides { get; } = Skin(new SkinArea(BodyPart.Breast, SkinFacing.Out));

    /// <summary>Straight out from the pelvis's skin, all round.</summary>
    public static CoverageCheck Pelvis { get; } = Skin(new SkinArea(BodyPart.Pelvis));

    /// <summary>The lower half of the cleft between the buttocks: tight pants follow it, loose ones bridge it.</summary>
    public static CoverageCheck ButtCleftLow { get; } = Skin(new SkinArea(BodyPart.Butt, SkinFacing.Back | SkinFacing.In, BodySide.Middle, 0.5f, 1f));

    /// <summary>Straight out from the buttocks' skin.</summary>
    public static CoverageCheck Buttocks { get; } = Skin(new SkinArea(BodyPart.Butt));

    /// <summary>Straight out from the chest's front: a man's chest, or the chest round a woman's breasts.</summary>
    public static CoverageCheck ChestFront { get; } = Skin(new SkinArea(BodyPart.Chest, SkinFacing.Front));

    /// <summary>Straight out from the upper back's skin.</summary>
    public static CoverageCheck ChestBack { get; } = Skin(new SkinArea(BodyPart.Chest, SkinFacing.Back, From: 0.3f, To: 0.7f));

    /// <summary>Straight out from all the upper back's skin, from the neck to below the shoulder blades, where a strap runs at whatever height.</summary>
    public static CoverageCheck UpperBack { get; } = Skin(new SkinArea(BodyPart.Chest, SkinFacing.Back));

    public static CoverageCheck ChestLeftSide { get; } = new(new BodyPoint(BodyRegion.Chest, 0.3f), new Aim(75), new Cone(12, 20));

    public static CoverageCheck ChestRightSide { get; } = new(new BodyPoint(BodyRegion.Chest, 0.3f), new Aim(-75), new Cone(12, 20));

    /// <summary>Straight out from each breast's front round the point standing furthest out, where the nipple is.</summary>
    public static CoverageCheck LeftNipple { get; } = Skin(new SkinArea(BodyPart.Breast, SkinFacing.Front, BodySide.Left, Tip: NippleReach));

    public static CoverageCheck RightNipple { get; } = Skin(new SkinArea(BodyPart.Breast, SkinFacing.Front, BodySide.Right, Tip: NippleReach));

    /// <summary>Straight out from the belly's front.</summary>
    public static CoverageCheck BellyFront { get; } = Skin(new SkinArea(BodyPart.Belly, SkinFacing.Front, To: 0.4f));

    /// <summary>Straight out from the whole belly's front, down to the pelvis.</summary>
    public static CoverageCheck BellyFrontWhole { get; } = Skin(new SkinArea(BodyPart.Belly, SkinFacing.Front));

    /// <summary>Forward and a little down from the belly's bones, at the navel.</summary>
    public static CoverageCheck Navel { get; } = new(new BodyPoint(BodyRegion.Belly, 0.2f), new Aim(0, -10), new Cone(12, 28));

    /// <summary>Cloth under the foot: what a ray from below meets before the foot's skin.</summary>
    public static ClothFilter UnderFootCloth { get; } = new(ClothOpacity.Any) { BeforeSkin = true };

    /// <summary>A shoe's sole: opaque cloth under the foot, not the sheer foot of a stocking.</summary>
    public static ClothFilter SoleCloth { get; } = new(ClothOpacity.Opaque) { BeforeSkin = true };

    /// <summary>Round the waist from side to side across the front.</summary>
    public static CoverageCheck Waist { get; } = new(new BodyPoint(BodyRegion.Waist), new Aim(0), new Fan(180, 49));

    /// <summary>Straight out from the upper arm's skin.</summary>
    public static CoverageCheck LeftUpperArm { get; } = Skin(new SkinArea(BodyPart.UpperArm, Side: BodySide.Left));

    public static CoverageCheck RightUpperArm { get; } = Skin(new SkinArea(BodyPart.UpperArm, Side: BodySide.Right));

    /// <summary>Up and back over the head from the head bone: a hood's cloth, or a helmet's.</summary>
    public static CoverageCheck OverHead { get; } = new(new BodyPoint(BodyRegion.Neck, 1), new Aim(180, 60), new Cone(30, 36), MaxDistance: 25);

    /// <summary>Back and down over the buttocks.</summary>
    public static CoverageCheck Rear { get; } = new(new BodyPoint(BodyRegion.Pelvis, 0.3f), new Aim(180, -20), new Cone(20, 36));

    public static CoverageCheck BetweenThighs { get; } = new(new BodyPoint(BodyRegion.Pelvis, 0), new Aim(180, -70), new Cone(10, 20), MaxDistance: 20);

    public static CoverageCheck PelvisBelow { get; } = new(new BodyPoint(BodyRegion.Pelvis, 0), new Aim(0, -90), new Cone(15, 36));

    /// <summary>Straight out from the hips' skin, each side.</summary>
    public static CoverageCheck LeftHip { get; } = Skin(new SkinArea(BodyPart.Pelvis, SkinFacing.Out, BodySide.Left));

    public static CoverageCheck RightHip { get; } = Skin(new SkinArea(BodyPart.Pelvis, SkinFacing.Out, BodySide.Right));

    /// <summary>Straight out from the pelvis's front below a belt at the waist, as the pelvis's skin reaches above one.</summary>
    public static CoverageCheck PelvisFrontUnderBelt { get; } = Skin(new SkinArea(BodyPart.Pelvis, SkinFacing.Front, From: BeltLine));

    /// <summary>Straight out from each hip below a belt at the waist.</summary>
    public static CoverageCheck LeftHipUnderBelt { get; } = Skin(new SkinArea(BodyPart.Pelvis, SkinFacing.Out, BodySide.Left, BeltLine));

    public static CoverageCheck RightHipUnderBelt { get; } = Skin(new SkinArea(BodyPart.Pelvis, SkinFacing.Out, BodySide.Right, BeltLine));

    // how far down the pelvis's skin a belt at the waist sits
    private const float BeltLine = 0.4f;

    /// <summary>From each vulva bone the skeleton has, or the pelvis without them.</summary>
    public static CoverageCheck Vulva { get; } = new(new BodyPoint(BodyRegion.Vulva), new Aim(0, -60), new Cone(15, 36), MaxDistance: 20);

    /// <summary>From the male genitals' base bones, or the pelvis without them; they sit further forward than the vulva.</summary>
    public static CoverageCheck Groin { get; } = new(new BodyPoint(BodyRegion.Groin), new Aim(0, -30), new Cone(20, 36), MaxDistance: 20);

    private static readonly float[] AlongFoot = [0, 0.2f, 0.4f, 0.6f, 0.8f, 1];

    /// <summary>Up at a shoe's underside, from heel to toes; what lies past the foot's skin is above it, not under it.</summary>
    public static IReadOnlyList<CoverageCheck> LeftUnderFoot { get; } = [.. AlongFoot.Select(a => UnderFoot(BodyRegion.LeftSole, a))];

    public static IReadOnlyList<CoverageCheck> RightUnderFoot { get; } = [.. AlongFoot.Select(a => UnderFoot(BodyRegion.RightSole, a))];

    /// <summary>The breasts of a woman, the chest's front of a man.</summary>
    public static CoverageCheck BreastsOrChest(MaleFemaleGender sex) => sex == MaleFemaleGender.Male ? ChestFront : Breasts;

    /// <summary>The genitals of a wearer of that sex.</summary>
    public static CoverageCheck Genitals(MaleFemaleGender sex) => sex == MaleFemaleGender.Male ? Groin : Vulva;

    /// <summary>A ring of rays at an angle round straight down from a point: skin seen that close under a curtain means it flashes.</summary>
    /// <param name="from">Where under the curtain to look from.</param>
    /// <param name="aim">Which way the ring centres on.</param>
    /// <param name="degrees">The ring's half angle: the narrower, the higher the risk.</param>
    public static CoverageCheck FlashRing(BodyPoint from, Aim aim, float degrees) => new(from, aim, new Cone(degrees, 48, Ring: true), MaxDistance: 80);

    /// <summary>
    /// How steep a look up under a curtain it still hides: fans out from the crotch, in front (azimuth 0) or behind (180),
    /// tilted down from level in steps, the steepest of a run blocked without a gap; 0 to 1 is level to straight down. Cloth
    /// on the skin is passed, so a panel's top lying on the belly leaves the steps above its run open.
    /// </summary>
    /// <param name="name">How a reason names it.</param>
    /// <param name="azimuth">Which way the fans look.</param>
    /// <param name="cloth">Which cloth counts.</param>
    public static CoverageHem UnderCurtain(string name, float azimuth, ClothFilter cloth) =>
        new(name, [.. Below.Select(b => (Math.Round(b / 90d, 2), new CoverageCheck(new BodyPoint(BodyRegion.Crotch, 0), new Aim(azimuth, -b), new Fan(10, 5), MaxDistance: 60, PastSkin: OnSkin)))], 0.5, cloth, Lead: Below.Length - 1);

    private static readonly float[] Below = [10, 20, 30, 40, 50, 60, 70, 80];

    // cloth on the skin, as panties under a curtain are
    private const float OnSkin = 3;

    private static CoverageCheck UnderFoot(BodyRegion sole, float along) => new(new BodyPoint(sole, along), new Aim(Elevation: 90), new Cone(), MinDistance: 0, MaxDistance: 50);

    /// <summary>Straight out from the skin of an area.</summary>
    public static CoverageCheck Skin(SkinArea area) => new(area, new Aim(Elevation: 90), new Cone(), MinDistance: 0, MaxDistance: 15);

    // skin rays start 1.5 inside the skin, so this passes cloth within 1.5 of it
    private static CoverageCheck Outer(CoverageCheck skin) => skin with { MinDistance = 3 };
}
