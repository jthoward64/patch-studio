// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Coverage;
using static PatchStudio.Patchers.Kit.BodyChecks;
using static PatchStudio.Patchers.Kit.Terms;

namespace PatchStudio.Patchers.Kit;

/// <summary>What makes a garment of each kind, as terms: first guesses, to be tuned against real outfits.</summary>
/// <remarks>Each takes which cloth counts: a garment's shape counts see-through cloth, what it hides only opaque.</remarks>
public static class Garments
{
    /// <summary>Cloth hugging the leg.</summary>
    public static ClothFilter Stocking { get; } = new(ClothOpacity.Any, MaxGap: 1);

    private const int NecklineBands = 6;

    /// <summary>
    /// How far down the chest's front a neckline stays open, along the middle, in sixths of the chest from the top: up to a
    /// sixth for the neck's base, a third or a half between the breasts, two thirds and more past them.
    /// </summary>
    public static CoverageHem Cleavage { get; } = new(
        "breastbone",
        [.. Enumerable.Range(0, NecklineBands).Select(b => (Math.Round((b + 1) / (double)NecklineBands, 2), Skin(new SkinArea(BodyPart.Chest, SkinFacing.Front, BodySide.Middle, b / (float)NecklineBands, (b + 1) / (float)NecklineBands))))],
        Covered: 0.5,
        new ClothFilter(ClothOpacity.Any),
        Bare: true);

    /// <summary>The breasts' skin, or a man's chest.</summary>
    public static CoverageTerm[] Front(MaleFemaleGender sex, ClothFilter? cloth = null) =>
        [BreastsCovered(sex, sex == MaleFemaleGender.Female ? 0.4 : 0.8, cloth)];

    /// <summary><see cref="BodyChecks.BreastsOrChest"/> at least this covered.</summary>
    public static CoverageTerm BreastsCovered(MaleFemaleGender sex, double atLeast, ClothFilter? cloth = null) => Covered(BreastsName(sex), BreastsOrChest(sex), atLeast, cloth);

    /// <summary><see cref="BodyChecks.BreastsOrChest"/> at most this covered.</summary>
    public static CoverageTerm BreastsBare(MaleFemaleGender sex, double atMost, ClothFilter? cloth = null) => Open(BreastsName(sex), BreastsOrChest(sex), atMost, cloth);

    private static string BreastsName(MaleFemaleGender sex) => sex == MaleFemaleGender.Female ? "breasts" : "chest front";

    /// <summary>
    /// A top rather than a bra: the breasts and more of the chest or belly than a bra covers. <see cref="Bra"/> takes what
    /// this leaves, so no garment is both.
    /// </summary>
    public static CoverageTerm[] Top(MaleFemaleGender sex, ClothFilter? cloth = null) =>
        sex == MaleFemaleGender.Female ? [.. Front(sex, cloth), Within(BeyondBreasts(cloth), TopBeyondBreasts, 1)] : Front(sex, cloth);

    /// <summary>How much of the torso is covered: chest, breasts, belly, pelvis and buttocks, each counted alike.</summary>
    public static CoverageMeanShare Torso(ClothFilter? cloth = null) =>
        new("torso", [.. new[] { Chest, Breasts, Belly, Pelvis, Buttocks }.Select(c => new CoverageShare("", c, cloth))]);

    /// <summary>The crotch, rear and hips, and a trouser leg's inner wall close by; the length is the caller's. Low-slung or string-sided pants leave much of the hips bare.</summary>
    public static CoverageTerm[] Pants(MaleFemaleGender sex, Leg leg, ClothFilter? cloth = null) =>
        [.. Trunk(sex, cloth), Covered($"{leg.Name} inner thigh", leg.InnerThigh, 0.6, cloth)];

    /// <summary>Pants whose legs may end high on the thigh: the legs' inner walls are looked for at the top of the thighs.</summary>
    public static CoverageTerm[] Shorts(MaleFemaleGender sex, ClothFilter? cloth = null) =>
        [.. Trunk(sex, cloth), Covered("inner thighs' top", InnerThighsTop, 0.6, cloth)];

    private static CoverageTerm[] Trunk(MaleFemaleGender sex, ClothFilter? cloth) =>
    [
        Covered("crotch", Genitals(sex), 0.8, cloth), Covered("rear", Rear, 0.8, cloth), Covered("between thighs", BetweenThighs, 0.8, cloth),
        Covered("left hip", LeftHip, 0.4, cloth), Covered("right hip", RightHip, 0.4, cloth),
    ];

    /// <summary>The top of both thighs mostly bare, as underwear leaves them and a skirt hanging over them does not.</summary>
    public static CoverageTerm[] HighThighsBare(ClothFilter? cloth = null) =>
        [.. Leg.Both.Select(p => Open($"{p.Measured.Name} high thigh", p.Measured.AroundThigh(0.1f), 0.3, cloth))];

    /// <summary>
    /// Hot pants: the crotch and seat, cut so short the bottom of the buttocks shows and the thigh is bare, with more at the
    /// hip than a panty has.
    /// </summary>
    public static CoverageTerm[] HotPants(MaleFemaleGender sex, Leg leg, ClothFilter? cloth = null) =>
    [
        Covered("crotch", Genitals(sex), 0.8, cloth), Covered("seat", Seat, 0.6, cloth), Within(leg.Hem(cloth), 0, 0.15),
        Within(new CoverageShare("buttocks", Buttocks, cloth), 0.2, 0.8), Under("buttocks' bottom", ButtLow, 0.5, cloth), Covered($"{leg.Name} hip", leg.Hip, 0.2, cloth),
    ];

    /// <summary>At the hips and hanging clear of the inner thigh; the length is the caller's. A low-slung skirt leaves much of the hips bare.</summary>
    public static CoverageTerm[] Skirt(Leg leg, ClothFilter? cloth = null) =>
        [Covered("left hip", LeftHip, 0.4, cloth), Covered("right hip", RightHip, 0.4, cloth), Open($"{leg.Name} inner thigh", leg.InnerThigh, 0.3, cloth)];

    /// <summary>The most of the body underwear covers, garters and stockings of a lingerie set included.</summary>
    public const double UnderwearBody = 0.4;

    /// <summary>The least share of the chest's or belly's skin beyond the breasts a top covers, and a bra does not.</summary>
    public const double TopBeyondBreasts = 0.3;

    /// <summary>A bra: this much of the breasts' skin, and less of the chest and belly than a <see cref="Top"/>.</summary>
    public static CoverageTerm[] Bra(double atLeast, double atMost, ClothFilter? cloth = null) =>
        [Within(new CoverageShare("breasts", Breasts, cloth), atLeast, atMost), Under(BeyondBreasts(cloth), TopBeyondBreasts)];

    private static CoverageMostShare BeyondBreasts(ClothFilter? cloth) => new("chest or belly", [new CoverageShare("chest", Chest, cloth), new CoverageShare("belly", Belly, cloth)]);

    /// <summary>A panty: the crotch, not the thighs or belly, and little of the body; how much behind is the caller's.</summary>
    public static CoverageTerm[] Panty(MaleFemaleGender sex, Leg leg, ClothFilter? cloth = null) =>
        [Covered("crotch", Genitals(sex), 0.8, cloth), Open($"{leg.Name} high thigh", leg.AroundThigh(0.1f), 0.3, cloth), Open("belly", BellyFront, 0.2, cloth), Open("body", Body, UnderwearBody, cloth)];

    // the share of the buttocks a panty's back covers that a thong's does not
    private const double FullBackButtocks = 0.35;

    // the share of the cleft a thong's strip covers that a string's does not
    private const double StripCleft = 0.2;

    /// <summary>A panty covering the buttocks.</summary>
    public static CoverageTerm FullBack(ClothFilter? cloth = null) => Covered("buttocks", Buttocks, FullBackButtocks, cloth);

    // the share of the pelvis's front a thong covers decently and a string barely
    private const double DecentFront = 0.5;

    /// <summary>A strip down the cleft between the buttocks, little of them else.</summary>
    public static CoverageTerm[] ThongBack(ClothFilter? cloth = null) =>
        [Under("buttocks", Buttocks, FullBackButtocks, cloth), Covered("cleft", ButtCleft, StripCleft, cloth)];

    /// <summary>
    /// A thong: little of the buttocks, and either a strip down the cleft or, where the strip is too thin to see, the front
    /// decently covered, as a string's is not. Each is suggested on its own.
    /// </summary>
    public static IReadOnlyList<CoverageTerm[]> Thong(ClothFilter? cloth = null) =>
    [
        ThongBack(cloth),
        [Under("buttocks", Buttocks, FullBackButtocks, cloth), Under("cleft", ButtCleft, StripCleft, cloth), Covered("front", PelvisFront, DecentFront, cloth)],
    ];

    /// <summary>A string, or nothing, behind, and barely the crotch in front: the cleft and the pelvis's front mostly bare.</summary>
    public static CoverageTerm[] StringBack(ClothFilter? cloth = null) =>
        [Open("buttocks", Buttocks, 0.12, cloth), Under("cleft", ButtCleft, StripCleft, cloth), Under("front", PelvisFront, DecentFront, cloth)];

    // the share of the waist a string's side strings cover, and a C-string's absent ones do not
    private const double SideStrings = 0.02;

    /// <summary>A G-string: a string behind, held up by strings round the waist.</summary>
    public static CoverageTerm[] GStringBack(ClothFilter? cloth = null) => [.. StringBack(cloth), Covered("waist", WaistRing, SideStrings, cloth)];

    /// <summary>A C-string: a string behind, or nothing, and nothing round the waist.</summary>
    public static CoverageTerm[] CStringBack(ClothFilter? cloth = null) => [.. StringBack(cloth), Under("waist", WaistRing, SideStrings, cloth)];

    /// <summary>Cloth hugging the low thigh and calf, with nothing between the thighs as pants and pantyhose have.</summary>
    public static CoverageTerm[] Stockings(Leg leg) =>
    [
        Covered($"{leg.Name} low thigh stocking", leg.AroundThigh(0.9f), 0.6, Stocking), Covered($"{leg.Name} calf stocking", leg.AroundCalf(0.5f), 0.6, Stocking),
        Open("inner thighs' top", InnerThighsTop, 0.3, new ClothFilter(ClothOpacity.Any)),
    ];
}
