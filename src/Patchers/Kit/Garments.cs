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

    private static readonly float[] Neckline = [0.85f, 0.7f, 0.55f, 0.4f, 0.25f, 0.1f];

    /// <summary>How far down the breastbone a neckline stays open, close in, in steps of 0.15: 0 none, 0.45 to 0.75 between the breasts, 0.9 past them.</summary>
    public static CoverageHem Cleavage { get; } = new(
        "breastbone",
        [.. Neckline.Select(a => (1d - a, new CoverageCheck(new BodyPoint(BodyRegion.Chest, a), new Aim(0), new Cone(6, 5), MaxDistance: 15)))],
        Covered: 0.5,
        new ClothFilter(ClothOpacity.Any),
        Bare: true);

    /// <summary>The breasts' skin, or a man's chest.</summary>
    public static CoverageTerm[] Front(MaleFemaleGender sex, ClothFilter? cloth = null) =>
        sex == MaleFemaleGender.Female ? [Covered("breasts", BreastSkin, 0.4, cloth)] : [Covered("chest front", ChestFront, 0.8, cloth)];

    /// <summary>
    /// A top rather than a bra: the breasts and more of the chest or belly than a bra covers. <see cref="Bra"/> takes what
    /// this leaves, so no garment is both.
    /// </summary>
    public static CoverageTerm[] Top(MaleFemaleGender sex, ClothFilter? cloth = null) =>
        sex == MaleFemaleGender.Female ? [.. Front(sex, cloth), Within(BeyondBreasts(cloth), TopBeyondBreasts, 1)] : Front(sex, cloth);

    /// <summary>The crotch, rear and hips, and a trouser leg's inner wall close by; the length is the caller's. Low-slung or string-sided pants leave much of the hips bare.</summary>
    public static CoverageTerm[] Pants(MaleFemaleGender sex, Leg leg, ClothFilter? cloth = null) =>
    [
        Covered("crotch", Genitals(sex), 0.8, cloth), Covered("rear", Rear, 0.8, cloth), Covered("between thighs", BetweenThighs, 0.8, cloth),
        Covered("left hip", LeftHip, 0.4, cloth), Covered("right hip", RightHip, 0.4, cloth), Covered($"{leg.Name} inner thigh", leg.InnerThigh, 0.6, cloth),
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
        [Within(new CoverageShare("breasts", BreastSkin, cloth), atLeast, atMost), Within(BeyondBreasts(cloth), 0, Math.BitDecrement(TopBeyondBreasts))];

    private static CoverageMostShare BeyondBreasts(ClothFilter? cloth) => new("chest or belly", [new CoverageShare("chest", ChestSkin, cloth), new CoverageShare("belly", BellySkin, cloth)]);

    /// <summary>A panty: the crotch, not the thighs or belly, and little of the body; how much behind is the caller's.</summary>
    public static CoverageTerm[] Panty(MaleFemaleGender sex, Leg leg, ClothFilter? cloth = null) =>
        [Covered("crotch", Genitals(sex), 0.8, cloth), Open($"{leg.Name} high thigh", leg.AroundThigh(0.1f), 0.3, cloth), Open("belly", BellyFront, 0.2, cloth), Open("body", Body, UnderwearBody, cloth)];

    /// <summary>A panty covering the buttocks.</summary>
    public static CoverageTerm FullBack(ClothFilter? cloth = null) => Covered("buttocks", ButtSkin, 0.4, cloth);

    /// <summary>A strip across the buttocks.</summary>
    public static CoverageTerm[] ThongBack(ClothFilter? cloth = null) => [Open("buttocks", ButtSkin, 0.35, cloth), Within(new CoverageShare("rear", RearDense, cloth), 0.12, 0.5)];

    /// <summary>A string, or nothing, across the buttocks.</summary>
    public static CoverageTerm[] StringBack(ClothFilter? cloth = null) => [Open("buttocks", ButtSkin, 0.35, cloth), Open("rear", RearDense, 0.12, cloth)];

    /// <summary>Cloth hugging the low thigh and calf, with nothing between the thighs as pants and pantyhose have.</summary>
    public static CoverageTerm[] Stockings(Leg leg) =>
    [
        Covered($"{leg.Name} low thigh stocking", leg.AroundThigh(0.9f), 0.6, Stocking), Covered($"{leg.Name} calf stocking", leg.AroundCalf(0.5f), 0.6, Stocking),
        Open("between thighs", BetweenThighs, 0.3, new ClothFilter(ClothOpacity.Any)),
    ];
}
