// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Coverage;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Outfit keywords that follow from what an armor covers. First guesses at checks and shares, to be tuned against real outfits.</summary>
internal static class CoverageRules
{
    private static readonly CoverageCheck ChestFront = new(new BodyPoint(BodyRegion.Chest, 0.35f), new Aim(0), new Cone(25, 9));
    private static readonly CoverageCheck ChestBack = new(new BodyPoint(BodyRegion.Chest, 0.35f), new Aim(180), new Cone(25, 9));
    // straight out along each breast's bones, from partway along them; none where the skeleton has no breast bones
    private static readonly CoverageCheck NippleLeft = new(new BodyPoint(BodyRegion.LeftBreast, 0.6f), new Aim(), new Cone(8, 5));
    private static readonly CoverageCheck NippleRight = new(new BodyPoint(BodyRegion.RightBreast, 0.6f), new Aim(), new Cone(8, 5));
    private static readonly CoverageCheck Navel = new(new BodyPoint(BodyRegion.Belly, 0.2f), new Aim(0, -10), new Cone(12, 7));
    // from each genital bone the skeleton has, or the pelvis without them; the male sit further forward
    private static readonly CoverageCheck Genitals = new(new BodyPoint(BodyRegion.Vulva), new Aim(0, -60), new Cone(15, 9), MaxDistance: 20);
    private static readonly CoverageCheck MaleGenitals = new(new BodyPoint(BodyRegion.Groin), new Aim(0, -30), new Cone(20, 9), MaxDistance: 20);
    // straight out from points spread over the naked body: the share of it the armor covers
    private static readonly CoverageCheck Body = new(new BodyPoint(BodyRegion.Skin), new Aim(Elevation: 90), new Cone(), MaxDistance: 15);
    private static readonly CoverageCheck Waist = new(new BodyPoint(BodyRegion.Waist), new Aim(0), new Fan(180, 13));
    private static readonly CoverageCheck PelvisFront = new(new BodyPoint(BodyRegion.Pelvis, 0.3f), new Aim(0, -20), new Cone(20, 9));
    private static readonly CoverageCheck PelvisBack = new(new BodyPoint(BodyRegion.Pelvis, 0.3f), new Aim(180, -20), new Cone(20, 9));
    private static readonly CoverageCheck BetweenThighs = new(new BodyPoint(BodyRegion.Pelvis, 0), new Aim(180, -70), new Cone(10, 5), MaxDistance: 20);
    private static readonly CoverageCheck LeftHip = new(new BodyPoint(BodyRegion.Pelvis, 0.3f), new Aim(90, -10), new Cone(15, 5));
    private static readonly CoverageCheck RightHip = new(new BodyPoint(BodyRegion.Pelvis, 0.3f), new Aim(-90, -10), new Cone(15, 5));
    private static readonly CoverageCheck PelvisBelow = new(new BodyPoint(BodyRegion.Pelvis, 0), new Aim(0, -90), new Cone(15, 9));

    // a curtain flashes when skin shows that close to straight down: the narrower the gap, the higher the risk
    private static CoverageCheck FlashRing(float degrees) => new(new BodyPoint(BodyRegion.Pelvis, 0), new Aim(0, -90), new Cone(degrees, 12, Ring: true), MaxDistance: 80);

    private static readonly string[] BodyPieces = ["ArmorCuirass", "ClothingBody"];

    private static readonly string[] PelvicCurtains = ["AND_PelvicCurtain", "AND_PelvicCurtainT", "AND_Miniskirt", "AND_MiniskirtT"];

    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        Female("AND_ArmorTop", Covered("chest front", ChestFront, 0.8), Covered("chest back", ChestBack, 0.8)),
        Female("AND_ArmorBottom", Covered("pelvis front", PelvisFront, 0.8), Covered("pelvis back", PelvisBack, 0.8), Covered("pelvis below", PelvisBelow, 0.8), Covered("between thighs", BetweenThighs, 0.8), Covered("left hip", LeftHip, 0.8), Covered("right hip", RightHip, 0.8)),
        // cloth behind, none in front
        Female("AND_ShowgirlSkirt", Covered("pelvis back", PelvisBack, 0.8), Open("genitals", Genitals, 0.25)),
        Male("AND_HimboSkirt", Covered("pelvis back", PelvisBack, 0.8), Open("genitals", MaleGenitals, 0.25)),
        // how much of the body is covered, and whether what is worn hides anything; the naked ones only on body pieces,
        // which Advanced Nudity Detection takes as covering everything unless told otherwise
        Female("AND_CoversAll", Covered("body", Body, 0.95)),
        Female("AND_NearlyNaked", Covered("body", Body, 0.01), Open("body", Body, 0.15), Open("genitals", Genitals, 0.25), Open("left nipple", NippleLeft, 0.25), Open("right nipple", NippleRight, 0.25)) with { Requires = BodyPieces },
        Female("AND_EffectivelyNaked", Open("body", Body, 0.01), Open("genitals", Genitals, 0.25), Open("left nipple", NippleLeft, 0.25), Open("right nipple", NippleRight, 0.25)) with { Requires = BodyPieces },
        Male("AND_CoversAll_Male", Covered("body", Body, 0.95)),
        Male("AND_NearlyNaked_Male", Covered("body", Body, 0.01), Open("body", Body, 0.15), Open("genitals", MaleGenitals, 0.25)) with { Requires = BodyPieces },
        Male("AND_EffectivelyNaked_Male", Open("body", Body, 0.01), Open("genitals", MaleGenitals, 0.25)) with { Requires = BodyPieces },
        .. Pair("CoveredNipples", "ExposedNipples", ("left nipple", NippleLeft), ("right nipple", NippleRight)),
        .. Pair("CoveredNavel", "ExposedNavel", ("navel", Navel)),
        .. Pair("CoveredGenitals", "ExposedGenitals", 0.6, 0.25, MaleFemaleGender.Female, ("genitals", Genitals)),
        .. Pair("CoveredGenitals", "ExposedGenitals", 0.6, 0.25, MaleFemaleGender.Male, ("genitals", MaleGenitals)),
        .. Pair("CoveredWaist", "ExposedWaist", 0.85, 0.3, ("waist", Waist)),
        Flash("AND_PelvicFlashRiskExtreme", Open("5 degrees", FlashRing(5))),
        Flash("AND_PelvicFlashRiskHigh", Covered("5 degrees", FlashRing(5), 0.5), Open("10 degrees", FlashRing(10))),
        Flash("AND_PelvicFlashRisk", Covered("10 degrees", FlashRing(10), 0.5), Open("20 degrees", FlashRing(20))),
        Flash("AND_PelvicFlashRiskLow", Covered("20 degrees", FlashRing(20), 0.5)),
    ];

    private static CoverageTerm Covered(string name, CoverageCheck check, double atLeast) => new(new CoverageShare(name, check), AtLeast: atLeast);

    private static CoverageTerm Open(string name, CoverageCheck check, double atMost = 0.5) => new(new CoverageShare(name, check), AtMost: atMost);

    private static CoverageRule Female(string keyword, params CoverageTerm[] terms) => new(keyword, MaleFemaleGender.Female, terms);

    private static CoverageRule Male(string keyword, params CoverageTerm[] terms) => new(keyword, MaleFemaleGender.Male, terms);

    private static CoverageRule Flash(string keyword, params CoverageTerm[] terms) => new(keyword, MaleFemaleGender.Female, terms, PelvicCurtains);

    private static IEnumerable<CoverageRule> Pair(string covered, string exposed, params (string Name, CoverageCheck Check)[] checks) => Pair(covered, exposed, 0.6, 0.25, checks);

    private static IEnumerable<CoverageRule> Pair(string covered, string exposed, double atLeast, double atMost, params (string Name, CoverageCheck Check)[] checks) =>
        [.. Pair(covered, exposed, atLeast, atMost, MaleFemaleGender.Female, checks), .. Pair(covered, exposed, atLeast, atMost, MaleFemaleGender.Male, checks)];

    // CAEKD's pairs: its male keywords end in M
    private static IEnumerable<CoverageRule> Pair(string covered, string exposed, double atLeast, double atMost, MaleFemaleGender sex, params (string Name, CoverageCheck Check)[] checks) =>
        from suffix in new[] { sex == MaleFemaleGender.Male ? "M" : "" }
        from rule in new[]
        {
            new CoverageRule(covered + suffix, sex, [.. checks.Select(c => Covered(c.Name, c.Check, atLeast))]),
            new CoverageRule(exposed + suffix, sex, [.. checks.Select(c => Open(c.Name, c.Check, atMost))]),
        }
        select rule;
}
