// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Coverage;
using PatchStudio.Patchers.Kit;
using static PatchStudio.Patchers.Kit.BodyChecks;
using static PatchStudio.Patchers.Kit.Garments;
using static PatchStudio.Patchers.Kit.Terms;
using static PatchStudio.Patchers.OutfitKeywords.Rules;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Advanced Nudity Detection's keywords: what an item covers, layer by layer, and how see-through or loose it hangs.</summary>
/// <remarks>Its keywords describe coverage, not the nudity state that follows; see-through variants are their own keywords, so the plain ones count opaque cloth.</remarks>
internal static class AndRules
{
    private static readonly ClothFilter Any = new(ClothOpacity.Any);

    // cloth this far off the skin hangs, as a curtain does
    private const double Hanging = 1.5;

    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        .. Layer("AND_ArmorTop", "AND_ArmorTop_Male", (sex, c) => [.. Chest(sex, 0.8, c), Covered("chest back", ChestBack, 0.8, c)], ChestSkin, noCover: true),
        .. Layer("AND_Bra", "AND_Bra_Male", (sex, c) => [.. Chest(sex, 0.3, c), Open("chest back", ChestBack, 0.5, c), Open("navel", Navel, 0.25, c), Open("body", Body, UnderwearBody, c)], ChestSkin, noCover: true),
        .. Layer("AND_ArmorBottom", "AND_ArmorBottom_Male", (_, c) => [Covered("pelvis front", PelvisFront, 0.8, c), Covered("pelvis back", Rear, 0.8, c), Covered("pelvis below", PelvisBelow, 0.8, c), Covered("between thighs", BetweenThighs, 0.8, c), Covered("left hip", LeftHip, 0.8, c), Covered("right hip", RightHip, 0.8, c)], _ => PelvisFront, noCover: true),
        // thong-like pants: the front and the tops of the thighs, not the rear
        .. Layer("AND_Hotpants", "AND_Hotpants_Male", (sex, c) => [Covered("genitals", Genitals(sex), 0.6, c), Open("buttocks", ButtSkin, 0.35, c), Covered("left high thigh", Leg.Left.AroundThigh(0.1f), 0.5, c), Covered("right high thigh", Leg.Right.AroundThigh(0.1f), 0.5, c)], Genitals),
        // cloth behind, none in front
        .. Layer("AND_ShowgirlSkirt", "AND_HimboSkirt", (sex, c) => [Covered("pelvis back", Rear, 0.8, c), Open("genitals", Genitals(sex), 0.25, c)], _ => Rear),
        // the crotch, then how much of the buttocks, a strip across them, or nothing behind or at the hips
        .. Layer("AND_Underwear", "AND_Underwear_Male", (sex, c) => [Covered("genitals", Genitals(sex), 0.6, c), FullBack(c), Open("body", Body, UnderwearBody, c)], Genitals, noCover: true),
        .. Layer("AND_Thong", "AND_Thong_Male", (sex, c) => [Covered("genitals", Genitals(sex), 0.6, c), .. ThongBack(c), Open("body", Body, UnderwearBody, c)], Genitals, noCover: true),
        .. Layer("AND_CString", "AND_BananaHammock", (sex, c) => [Covered("genitals", Genitals(sex), 0.6, c), Open("rear", RearDense, 0.12, c), .. sex == MaleFemaleGender.Female ? [Open("left hip", LeftHip, 0.1, c), Open("right hip", RightHip, 0.1, c)] : Array.Empty<CoverageTerm>(), Open("body", Body, UnderwearBody, c)], Genitals),
        // worn but covering nothing: a frame round the breasts, a top that leaves them out, a bottom open at crotch and rear, crotchless panties
        .. ForEach("AND_Bra_NoCover", "AND_Bra_NoCover_Male", sex => [.. ChestOpen(sex, 0.1), Within(new CoverageShare("chest back", ChestBack, Any), 0.05, 0.5), Open("body", Body, UnderwearBody, Any)]),
        .. ForEach("AND_ArmorTop_NoCover", "AND_ArmorTop_NoCover_Male", sex => [.. ChestOpen(sex, 0.1), Covered("chest back", ChestBack, 0.8, Any)]),
        .. ForEach("AND_ArmorBottom_NoCover", "AND_ArmorBottom_NoCover_Male", sex => [Covered("left hip", LeftHip, 0.8, Any), Covered("right hip", RightHip, 0.8, Any), Open("genitals", Genitals(sex), 0.1, Any), Open("rear", Rear, 0.1, Any)]),
        .. ForEach("AND_Underwear_NoCover", "AND_Underwear_NoCover_Male", sex => [Covered("left hip", LeftHip, 0.3, Any), Covered("right hip", RightHip, 0.3, Any), Open("genitals", Genitals(sex), 0.1, Any), FullBack(Any), Open("body", Body, UnderwearBody, Any)]),
        .. ForEach("AND_Thong_NoCover", "AND_Thong_NoCover_Male", sex => [Covered("left hip", LeftHip, 0.3, Any), Covered("right hip", RightHip, 0.3, Any), Open("genitals", Genitals(sex), 0.1, Any), .. ThongBack(Any), Open("body", Body, UnderwearBody, Any)]),
        // curtains: cloth hanging off the body with open space beneath, only in front, only behind, or both
        .. Curtain("AND_PelvicCurtain", sex => [.. Hangs("genitals", Genitals(sex)), Open("between thighs", BetweenThighs, 0.3, Any), Open("pelvis back", Rear, 0.3, Any)], Genitals),
        .. Curtain("AND_AssCurtain", sex => [.. Hangs("pelvis back", Rear), Open("between thighs", BetweenThighs, 0.3, Any), Open("genitals", Genitals(sex), 0.3, Any)], _ => Rear),
        .. Curtain("AND_Miniskirt", sex => [.. Hangs("genitals", Genitals(sex)), .. Hangs("pelvis back", Rear), Open("between thighs", BetweenThighs, 0.3, Any)], Genitals),
        .. Curtain("AND_ChestCurtain", sex => [.. Hangs("chest", ChestSkin(sex)), Open("left side", ChestLeftSide, 0.3, Any), Open("right side", ChestRightSide, 0.3, Any)], ChestSkin),
        // a skirt so short it covers nothing that matters: round the hips, not over the genitals or rear
        .. ForEach("AND_Microskirt", "AND_Microskirt_Male", sex => [Covered("left hip", LeftHip, 0.8, Any), Covered("right hip", RightHip, 0.8, Any), Covered("pelvis front", PelvisFront, 0.5, Any), Open("genitals", Genitals(sex), 0.25), Open("pelvis back", Rear, 0.25), Open($"{Leg.Left.Name} inner thigh", Leg.Left.InnerThigh, 0.3, Any)]),
        // pasties: a patch over the nipples, or the vulva alone with nothing between the thighs or behind
        .. ForEach("AND_NipplePasties", "AND_NipplePasties_Male", _ => [Within(new CoverageShare("breasts", BreastSkin), 0.02, 0.15), Open("body", Body, 0.05)]),
        Female("AND_VaginaPasties", [Covered("genitals", Vulva, 0.6), Open("between thighs", BetweenThighs, 0.1), Open("rear", RearDense, 0.05), Open("left hip", LeftHip, 0.05), Open("right hip", RightHip, 0.05), Open("body", Body, 0.03)]),
        // how much of the body is covered, and whether what is worn hides anything; the naked ones only on body pieces
        .. ForEach("AND_CoversAll", "AND_CoversAll_Male", _ => [Covered("body", Body, 0.95)]),
        .. ForEach("AND_NearlyNaked", "AND_NearlyNaked_Male", sex => [Covered("body", Body, 0.01), Open("body", Body, 0.15), .. Bare(sex)], BodyPieces),
        .. ForEach("AND_EffectivelyNaked", "AND_EffectivelyNaked_Male", sex => [Open("body", Body, 0.01), .. Bare(sex)], BodyPieces),
        // a curtain flashes when skin shows that close to straight under it: the narrower the gap, the higher the risk
        .. Flash("Pelvic", new BodyPoint(BodyRegion.Pelvis, 0), new Aim(0, -90), ["AND_PelvicCurtain", "AND_PelvicCurtainT", "AND_Miniskirt", "AND_MiniskirtT"]),
        .. Flash("Ass", new BodyPoint(BodyRegion.Pelvis, 0), new Aim(180, -70), ["AND_AssCurtain", "AND_AssCurtainT", "AND_Miniskirt", "AND_MiniskirtT"]),
        .. Flash("Chest", new BodyPoint(BodyRegion.Belly, 1), new Aim(0, 70), ["AND_ChestCurtain", "AND_ChestCurtainT"]),
    ];

    private static CoverageCheck ChestSkin(MaleFemaleGender sex) => sex == MaleFemaleGender.Female ? BreastSkin : ChestFront;

    private static CoverageTerm[] Chest(MaleFemaleGender sex, double atLeast, ClothFilter cloth) => [Covered(sex == MaleFemaleGender.Female ? "breasts" : "chest front", ChestSkin(sex), atLeast, cloth)];

    private static CoverageTerm[] ChestOpen(MaleFemaleGender sex, double atMost) => [Open(sex == MaleFemaleGender.Female ? "breasts" : "chest front", ChestSkin(sex), atMost, Any)];

    // nothing hidden: neither genitals nor nipples
    private static CoverageTerm[] Bare(MaleFemaleGender sex) =>
        sex == MaleFemaleGender.Female
            ? [Open("genitals", Vulva, 0.25), Open("left nipple", LeftNipple, 0.25), Open("right nipple", RightNipple, 0.25)]
            : [Open("genitals", Groin, 0.25)];

    private static CoverageTerm[] Hangs(string name, CoverageCheck check) => [Covered(name, check, 0.6, Any), OffSkin(name, check, Hanging, double.PositiveInfinity)];

    // the keyword, its see-through grades, and where it has one, its no-cover form for cloth nearly all see-through
    private static IEnumerable<CoverageRule> Layer(string female, string male, Func<MaleFemaleGender, ClothFilter, CoverageTerm[]> terms, Func<MaleFemaleGender, CoverageCheck> key, bool noCover = false) =>
        from sex in Sexes
        let keyword = sex == MaleFemaleGender.Female ? female : male
        from rule in new[]
        {
            new CoverageRule(keyword, sex, terms(sex, ClothFilter.Opaque)),
            Graded(keyword, "T_Low", sex, terms(sex, Any), key(sex), 0.2, 0.4),
            Graded(keyword, "T", sex, terms(sex, Any), key(sex), 0.4, 0.65),
            Graded(keyword, "T_High", sex, terms(sex, Any), key(sex), 0.65, 0.85),
        }.Concat(noCover ? [new CoverageRule(Suffixed(keyword, "_NoCover"), sex, [.. terms(sex, Any), SeeThrough("cloth", key(sex), 0.85, 1)])] : [])
        select rule;

    // a curtain, and its one see-through form; men's end in _Male
    private static IEnumerable<CoverageRule> Curtain(string female, Func<MaleFemaleGender, CoverageTerm[]> terms, Func<MaleFemaleGender, CoverageCheck> key) =>
        from sex in Sexes
        let keyword = sex == MaleFemaleGender.Female ? female : female + "_Male"
        from rule in new[]
        {
            new CoverageRule(keyword, sex, [.. terms(sex), SeeThrough("cloth", key(sex), 0, 0.2)]),
            Graded(keyword, "T", sex, terms(sex), key(sex), 0.2, 1),
        }
        select rule;

    private static CoverageRule Graded(string keyword, string grade, MaleFemaleGender sex, CoverageTerm[] terms, CoverageCheck key, double atLeast, double atMost) =>
        new(Suffixed(keyword, grade), sex, [.. terms, SeeThrough("cloth", key, atLeast, atMost)]);

    // a variant keyword: men's keep _Male at the end
    private static string Suffixed(string keyword, string suffix) =>
        keyword.EndsWith("_Male", StringComparison.Ordinal) ? keyword[..^5] + suffix + "_Male" : keyword + suffix;

    private static IEnumerable<CoverageRule> ForEach(string female, string male, Func<MaleFemaleGender, CoverageTerm[]> terms, RecordTest? requires = null) =>
        [Female(female, terms(MaleFemaleGender.Female), requires), Male(male, terms(MaleFemaleGender.Male), requires)];

    // risk by how close to straight under the curtain skin shows: rings of 5, 10 and 20 degrees
    private static IEnumerable<CoverageRule> Flash(string part, BodyPoint origin, Aim aim, string[] curtains) =>
        from sex in Sexes
        let male = sex == MaleFemaleGender.Male ? "_Male" : ""
        let requires = RecordTest.AnyKeyword([.. curtains.Select(c => c + male)])
        from rule in new (string Level, CoverageTerm[] Terms)[]
        {
            ("Ultra", new[] { Open("5 degrees", FlashRing(origin, aim, 5), 0.2) }),
            ("Extreme", new[] { Within(new CoverageShare("5 degrees", FlashRing(origin, aim, 5)), 0.2, 0.5) }),
            ("High", new[] { Covered("5 degrees", FlashRing(origin, aim, 5), 0.5), Open("10 degrees", FlashRing(origin, aim, 10), 0.5) }),
            ("", new[] { Covered("10 degrees", FlashRing(origin, aim, 10), 0.5), Open("20 degrees", FlashRing(origin, aim, 20), 0.5) }),
            ("Low", new[] { Covered("20 degrees", FlashRing(origin, aim, 20), 0.5) }),
        }
        select new CoverageRule($"AND_{part}FlashRisk{rule.Level}{male}", sex, rule.Terms, requires);
}
