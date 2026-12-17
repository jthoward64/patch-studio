// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.MeshShape;
using static PatchStudio.Patchers.Kit.BodyChecks;
using static PatchStudio.Patchers.Kit.Terms;

namespace PatchStudio.Patchers.Kit;

/// <summary>What makes a garment of each kind, as terms: first guesses, to be tuned against real outfits.</summary>
/// <remarks>Each takes which cloth counts: a garment's shape counts see-through cloth, what it hides only opaque.</remarks>
public static class Garments
{
    /// <summary>Cloth hugging the leg.</summary>
    public static ClothFilter Stocking { get; } = new(ClothOpacity.Any, MaxGap: 1);

    // the share of the calf's cloth modelled solid from which it is a boot or greave
    private const double StockingSolid = 0.5;

    private const int NecklineBands = 6;

    /// <summary>
    /// How far down the chest's front a neckline stays open, along the middle, in sixths of the chest from the top: up to a
    /// sixth for the neck's base, a third or a half between the breasts, two thirds and more past them. A keyhole opening
    /// under a collar a sixth deep counts as open from the top.
    /// </summary>
    public static CoverageHem Cleavage { get; } = new(
        "breastbone",
        [.. Enumerable.Range(0, NecklineBands).Select(b => (Math.Round((b + 1) / (double)NecklineBands, 2), Skin(new SkinArea(BodyPart.Chest, SkinFacing.Front, BodySide.Middle, b / (float)NecklineBands, (b + 1) / (float)NecklineBands))))],
        Covered: 0.5,
        new ClothFilter(ClothOpacity.Any),
        Bare: true,
        Lead: 1);

    /// <summary>The breasts' skin, or a man's chest.</summary>
    public static MeshShapeTerm[] Front(MaleFemaleGender sex, ClothFilter? cloth = null) =>
        [BreastsCovered(sex, sex == MaleFemaleGender.Female ? 0.4 : 0.8, cloth)];

    /// <summary><see cref="BodyChecks.BreastsOrChest"/> at least this covered.</summary>
    public static MeshShapeTerm BreastsCovered(MaleFemaleGender sex, double atLeast, ClothFilter? cloth = null) => Covered(BreastsName(sex), BreastsOrChest(sex), atLeast, cloth);

    /// <summary>Each nipple and its areola at least this covered.</summary>
    public static MeshShapeTerm[] NipplesCovered(double atLeast, ClothFilter? cloth = null) =>
        [Covered(Regions.LeftNipple, LeftNipple, atLeast, cloth), Covered(Regions.RightNipple, RightNipple, atLeast, cloth)];

    // the most of the upper back and the breasts' undersides that pasties, held on by nothing, leave covered
    private const double PastiesBack = 0.005;
    private const double PastiesUnder = 0.1;

    /// <summary>Patches over both nipples held on by nothing round the back or under the breasts, whatever else is worn, leaving most of the breasts bare.</summary>
    public static MeshShapeTerm[] Pasties(ClothFilter? cloth = null) =>
        [.. NipplesCovered(0.5, cloth), Open(Regions.UnderTheBreasts, BreastUndersides, PastiesUnder, cloth), Open(Regions.UpperBack, UpperBack, PastiesBack, cloth), Open(Regions.Breasts, Breasts, PastiesBreasts, cloth)];

    /// <summary>Patches over both nipples, whatever holds them on: nothing under the breasts, and little of them covered beyond the nipples, as a bikini's cups or a bandeau cover more.</summary>
    public static MeshShapeTerm[] PastiesOnArmor(ClothFilter? cloth = null) =>
        [.. NipplesCovered(0.5, cloth), Open(Regions.UnderTheBreasts, BreastUndersides, PastiesUnder, cloth), Open(Regions.Breasts, Breasts, BandPastiesBreasts, cloth)];

    // the most of the breasts a band carrying pasties covers
    private const double BandPastiesBreasts = 0.4;

    // a one-piece top down the front covers this much of the breasts or more
    private const double PastiesBreasts = 0.6;

    /// <summary>What holds a top on that pasties lack, each alone enough: a strap or band round the back, or a band lying under the breasts, not cloth hanging there.</summary>
    public static IReadOnlyList<MeshShapeTerm> Held(ClothFilter? cloth = null) =>
        [Covered(Regions.UpperBack, UpperBack, Math.BitIncrement(PastiesBack), cloth), Covered(Regions.UnderTheBreasts, BreastUndersides, Math.BitIncrement(PastiesUnder), (cloth ?? ClothFilter.Opaque) with { MaxGap = BandGap })];

    // the most a band under the breasts stands off the skin, where hanging cloth stands further
    private const double BandGap = 1.5;

    /// <summary><see cref="BodyChecks.BreastsOrChest"/> at most this covered.</summary>
    public static MeshShapeTerm BreastsBare(MaleFemaleGender sex, double atMost, ClothFilter? cloth = null) => Open(BreastsName(sex), BreastsOrChest(sex), atMost, cloth);

    /// <summary><see cref="BodyChecks.BreastsOrChest"/>'s cloth this see-through.</summary>
    public static MeshShapeTerm BreastsSeeThrough(MaleFemaleGender sex, double atLeast, double atMost) => SeeThrough(BreastsName(sex), BreastsOrChest(sex), atLeast, atMost);

    /// <summary>At least this much of the cloth over <see cref="BodyChecks.BreastsOrChest"/> sheer.</summary>
    public static MeshShapeTerm BreastsMostlySheer(MaleFemaleGender sex, double atLeast) => new(new CoverageSheerShare(BreastsName(sex), BreastsOrChest(sex)), AtLeast: atLeast);

    private static string BreastsName(MaleFemaleGender sex) => sex == MaleFemaleGender.Female ? Regions.Breasts : Regions.ChestFront;

    /// <summary>
    /// A top rather than a bra: the breasts and more of the chest or belly than a bra covers. <see cref="Bra"/> takes what
    /// this leaves, so no garment is both.
    /// </summary>
    public static MeshShapeTerm[] Top(MaleFemaleGender sex, ClothFilter? cloth = null) =>
        sex == MaleFemaleGender.Female ? [.. Front(sex, cloth), Within(BeyondBreasts(cloth), TopBeyondBreasts, 1)] : Front(sex, cloth);

    /// <summary>How much of the torso is covered: chest, breasts, belly, pelvis and buttocks, each counted alike.</summary>
    public static CoverageMeanShare Torso(ClothFilter? cloth = null) =>
        new(Regions.Torso, [.. new[] { Chest, Breasts, Belly, Pelvis, Buttocks }.Select(c => new CoverageShare("", c, cloth))]);

    /// <summary>The crotch, rear and hips, and a trouser leg's inner wall close by; the length is the caller's. Low-slung or string-sided pants leave much of the hips bare.</summary>
    public static MeshShapeTerm[] Pants(MaleFemaleGender sex, Leg leg, ClothFilter? cloth = null) =>
        [.. Trunk(sex, cloth), Covered(Regions.InnerThigh(leg), leg.InnerThigh, 0.6, cloth)];

    /// <summary>Pants whose legs may end high on the thigh: the legs' inner walls are looked for at the top of the thighs.</summary>
    public static MeshShapeTerm[] Shorts(MaleFemaleGender sex, ClothFilter? cloth = null) =>
        [.. Trunk(sex, cloth), Covered(Regions.InnerThighsTop, InnerThighsTop, 0.6, cloth)];

    private static MeshShapeTerm[] Trunk(MaleFemaleGender sex, ClothFilter? cloth) =>
    [
        Covered(Regions.Crotch, Genitals(sex), 0.8, cloth), Covered(Regions.Rear, Rear, 0.8, cloth), Covered(Regions.BetweenThighs, BetweenThighs, 0.8, cloth),
        Covered(Regions.LeftHip, LeftHip, 0.4, cloth), Covered(Regions.RightHip, RightHip, 0.4, cloth),
    ];

    /// <summary>The top of both thighs mostly bare, as underwear leaves them and a skirt hanging over them does not.</summary>
    public static MeshShapeTerm[] HighThighsBare(ClothFilter? cloth = null) =>
        [.. Leg.Both.Select(p => Open(Regions.HighThigh(p.Measured), p.Measured.AroundThigh(0.1f), 0.3, cloth))];

    /// <summary>
    /// Hot pants: the crotch and seat, cut so short the bottom of the buttocks shows and the thigh is bare, with more at the
    /// hip than a panty has.
    /// </summary>
    public static MeshShapeTerm[] HotPants(MaleFemaleGender sex, Leg leg, ClothFilter? cloth = null) =>
    [
        Covered(Regions.Crotch, Genitals(sex), 0.8, cloth), Covered(Regions.Seat, Seat, 0.6, cloth), Within(leg.Hem(cloth), 0, 0.15),
        Within(new CoverageShare(Regions.Buttocks, Buttocks, cloth), 0.2, 0.8), Under(Regions.ButtocksBottom, ButtLow, 0.5, cloth), Covered(Regions.Hip(leg), leg.Hip, 0.2, cloth),
    ];

    /// <summary>How much of each hip a skirt round them covers.</summary>
    public const double SkirtHips = 0.4;

    /// <summary>
    /// At the hips, in front of the crotch and hanging clear of the inner thigh, without the opaque leg walls shorts have at the
    /// thighs' top; the length is the caller's. A low-slung skirt leaves much of the hips bare.
    /// </summary>
    public static MeshShapeTerm[] Skirt(Leg leg, ClothFilter? cloth = null) =>
    [
        Covered(Regions.LeftHip, LeftHip, SkirtHips, cloth), Covered(Regions.RightHip, RightHip, SkirtHips, cloth), Covered(Regions.CrotchFront, PelvisFrontLow, 0.15, cloth),
        .. ClearOfLegs(cloth, leg),
    ];

    /// <summary>
    /// Panels hanging in front of the crotch and behind over the buttocks, clear of the inner thigh as <see cref="Skirt"/> is,
    /// the hips left to the caller, as slits up the sides may bare them; the length is the caller's, by <see cref="Leg.PanelHem"/>.
    /// </summary>
    public static MeshShapeTerm[] PanelSkirt(Leg leg, ClothFilter? cloth = null) =>
    [
        Covered(Regions.CrotchFront, PelvisFrontLow, 0.5, cloth), Covered(Regions.Rear, ButtLowerHalf, 0.5, cloth),
        .. ClearOfLegs(cloth, leg),
    ];

    /// <summary>Hanging clear of each leg's inner thigh, without the opaque leg walls shorts have at the thighs' top: a skirt, not pants.</summary>
    /// <param name="cloth">Which cloth counts; opaque cloth when null.</param>
    /// <param name="legs">The legs it hangs clear of.</param>
    public static MeshShapeTerm[] ClearOfLegs(ClothFilter? cloth, params IReadOnlyList<Leg> legs) =>
        [.. legs.Select(leg => Open(Regions.InnerThigh(leg), leg.InnerThigh, 0.3, cloth)), Under(new CoverageShare(Regions.InnerThighsTop, InnerThighsTop, LegWalls), ShortsLegWalls)];

    // this much of the thighs' top inside covered by opaque cloth close by, the legs are shorts' or pants'; a skirt's cloth
    // there hangs well off it
    private const double ShortsLegWalls = 0.4;

    private static readonly ClothFilter LegWalls = new(MaxGap: 2);

    /// <summary>The most of the body underwear covers, garters and stockings of a lingerie set included.</summary>
    public const double UnderwearBody = 0.4;

    /// <summary>The least share of the chest's or belly's skin beyond the breasts a top covers, and a bra does not.</summary>
    public const double TopBeyondBreasts = 0.3;

    /// <summary>A bra: this much of the breasts' skin, and less of the chest and belly than a <see cref="Top"/>.</summary>
    public static MeshShapeTerm[] Bra(double atLeast, double atMost, ClothFilter? cloth = null) =>
        [Within(new CoverageShare(Regions.Breasts, Breasts, cloth), atLeast, atMost), Under(BeyondBreasts(cloth), TopBeyondBreasts)];

    private static CoverageMostShare BeyondBreasts(ClothFilter? cloth) => new(Regions.ChestOrBelly, [new CoverageShare(Regions.Chest, Chest, cloth), new CoverageShare(Regions.Belly, Belly, cloth)]);

    /// <summary>A panty: the crotch, not the thighs or belly, and little of the body; how much behind is the caller's.</summary>
    public static MeshShapeTerm[] Panty(MaleFemaleGender sex, Leg leg, ClothFilter? cloth = null) =>
        [Covered(Regions.Crotch, Genitals(sex), 0.8, cloth), OnCrotch(Regions.Crotch, sex), Open(Regions.HighThigh(leg), leg.AroundThigh(0.1f), 0.3, cloth), Open(Regions.Belly, BellyFront, 0.2, cloth), Open(Regions.Body, Body, UnderwearBody, cloth)];

    // the furthest underwear lies off the skin at the crotch; a loincloth's flap hangs 10 off
    private const double UnderwearGap = 3;

    /// <summary>Cloth over the crotch lying on the skin, as underwear does and a flap hanging in front does not; holds where the skin is unknown.</summary>
    /// <param name="name">How a reason names the crotch.</param>
    /// <param name="sex">Whose crotch.</param>
    public static MeshShapeTerm OnCrotch(string name, MaleFemaleGender sex) => OffSkin(name, Genitals(sex), 0, UnderwearGap) with { HoldsUnknown = true };

    // the share of the buttocks a panty's back covers that a thong's does not
    private const double FullBackButtocks = 0.35;

    // the share of the cleft a thong's strip covers that a string's does not
    private const double StripCleft = 0.2;

    /// <summary>A panty covering the buttocks.</summary>
    public static MeshShapeTerm FullBack(ClothFilter? cloth = null) => Covered(Regions.Buttocks, Buttocks, FullBackButtocks, cloth);

    // the share of the pelvis's front a thong covers decently and a string barely
    private const double DecentFront = 0.5;

    /// <summary>A strip down the cleft between the buttocks, little of them else.</summary>
    public static MeshShapeTerm[] ThongBack(ClothFilter? cloth = null) =>
        [Under(Regions.Buttocks, Buttocks, FullBackButtocks, cloth), Covered(Regions.Cleft, ButtCleft, StripCleft, cloth)];

    /// <summary>
    /// A thong: little of the buttocks, and either a strip down the cleft or, where the strip is too thin to see, the front
    /// decently covered, as a string's is not. Each is suggested on its own.
    /// </summary>
    public static IReadOnlyList<MeshShapeTerm[]> Thong(ClothFilter? cloth = null) =>
    [
        ThongBack(cloth),
        [Under(Regions.Buttocks, Buttocks, FullBackButtocks, cloth), Under(Regions.Cleft, ButtCleft, StripCleft, cloth), Covered(Regions.Front, PelvisFront, DecentFront, cloth)],
    ];

    /// <summary>A string, or nothing, behind, and barely the crotch in front: the cleft and the pelvis's front mostly bare.</summary>
    public static MeshShapeTerm[] StringBack(ClothFilter? cloth = null) =>
        [Open(Regions.Buttocks, Buttocks, 0.12, cloth), Under(Regions.Cleft, ButtCleft, StripCleft, cloth), Under(Regions.Front, PelvisFront, DecentFront, cloth)];

    // the share of the waist a string's side strings cover, and a C-string's absent ones do not
    private const double SideStrings = 0.02;

    /// <summary>A G-string: a string behind, held up by strings round the waist.</summary>
    public static MeshShapeTerm[] GStringBack(ClothFilter? cloth = null) => [.. StringBack(cloth), Covered(Regions.Waist, WaistRing, SideStrings, cloth)];

    /// <summary>A C-string: a string behind, or nothing, and nothing round the waist.</summary>
    public static MeshShapeTerm[] CStringBack(ClothFilter? cloth = null) => [.. StringBack(cloth), Under(Regions.Waist, WaistRing, SideStrings, cloth)];

    /// <summary>Cloth hugging the low thigh and calf, a sheet as a boot's leather or a greave is not, with nothing between the thighs as pants and pantyhose have.</summary>
    public static MeshShapeTerm[] Stockings(Leg leg) =>
    [
        Covered(Regions.LowThighStocking(leg), leg.AroundThigh(0.9f), 0.6, Stocking), Covered(Regions.CalfStocking(leg), leg.AroundCalf(0.5f), 0.6, Stocking),
        new(new CoverageSolid(Regions.CalfStocking(leg), leg.AroundCalf(0.5f)), AtMost: Math.BitDecrement(StockingSolid)) { HoldsUnknown = true },
        Open(Regions.InnerThighsTop, InnerThighsTop, 0.3, new ClothFilter(ClothOpacity.Any)),
    ];
}
