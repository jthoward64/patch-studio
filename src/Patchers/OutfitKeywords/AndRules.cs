// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.MeshShape;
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

    // how steep a look up from in front of the crotch, and from behind, cloth hanging there hides
    private static readonly CoverageHem UnderFront = UnderCurtain(Regions.FrontHanging, 0, Any);
    private static readonly CoverageHem UnderRear = UnderCurtain(Regions.RearHanging, 180, Any);

    // each flash risk by how steep a look under the curtain it hides; one hiding nothing is Extreme, as lists give it,
    // and none is Ultra, which they hardly use
    private static readonly (string Level, double From)[] FlashHems = [("Extreme", 0), ("High", 0.1), ("", 0.5), ("Low", 0.75)];

    public static IReadOnlyList<MeshShapeRule> All { get; } =
    [
        .. Layer("AND_ArmorTop", "AND_ArmorTop_Male", (sex, c) => [BreastsCovered(sex, 0.8, c), Covered(Regions.ChestBack, ChestBack, 0.6, c)], BreastsOrChest, noCover: true),
        // or one piece down the front from the breasts over the belly, as a backless leotard is
        .. Layer("AND_ArmorTop", "AND_ArmorTop_Male", (sex, c) => [BreastsCovered(sex, OnePieceBreasts, c), .. sex == MaleFemaleGender.Female ? NipplesCovered(0.8, c) : [], Covered(Regions.Belly, BellyFront, 0.6, c)], BreastsOrChest, noCover: true),
        // a bra is held on round the back or under the breasts, as pasties are not, and hides the nipples; shoulder
        // pieces standing off the back are not its back
        .. Enumerable.Range(0, Held().Count).SelectMany(way => Layer("AND_Bra", "AND_Bra_Male", (sex, c) => [BreastsCovered(sex, sex == MaleFemaleGender.Female ? BraBreasts : BraChest, c), Open(Regions.ChestBack, ChestBack, 0.5, c with { MaxGap = OnTheBack }), Open(Regions.Navel, Navel, 0.25, c), Open(Regions.Body, Body, UnderwearBody, c), .. sex == MaleFemaleGender.Female ? [Held(c)[way], .. NipplesCovered(NipplesHidden, c)] : Array.Empty<MeshShapeTerm>()], BreastsOrChest, noCover: true)),
        .. new[] { false, true }.SelectMany(skirt => Layer("AND_ArmorBottom", "AND_ArmorBottom_Male", (_, c) => ArmorBottom(c, skirt), _ => PelvisFront, noCover: true)),
        // thong-like pants: across the front below the belt and round the tops of the thighs, not the rear; a thong with
        // pieces at the hips leaves the front either side of it bare
        .. Layer("AND_Hotpants", "AND_Hotpants_Male", (sex, c) => [Covered(Regions.Genitals, Genitals(sex), 0.6, c), Covered(Regions.PelvisFront, PelvisFrontUnderBelt, 0.8, c), Open(Regions.Buttocks, Buttocks, 0.35, c), Covered(Regions.LeftHighThigh, Leg.Left.AroundThigh(0.1f), 0.5, c), Covered(Regions.RightHighThigh, Leg.Right.AroundThigh(0.1f), 0.5, c)], Genitals),
        // cloth behind, none in front, hanging from the waist, not the shoulders or head
        .. Layer("AND_ShowgirlSkirt", "AND_HimboSkirt", (sex, c) => [Covered(Regions.PelvisBack, Rear, 0.8, c), Open(Regions.PelvisFront, PelvisFront, 0.7, c), Open(Regions.Genitals, Genitals(sex), 0.25, c), Open(Regions.UpperBackHanging, ChestBack, 0.5, HangingCloth), Open(Regions.OverTheHead, OverHead, 0.5, Any)], _ => Rear),
        // the crotch, then how much of the buttocks, a strip across them, or nothing behind or at the hips, the thighs bare
        // under whatever hangs over them; worn under an opaque bottom, left unsaid
        .. Layer("AND_Underwear", "AND_Underwear_Male", (sex, c) => [Covered(Regions.Genitals, Genitals(sex), 0.6, c), OnCrotch(Regions.Genitals, sex), FullBack(c), .. HighThighsBare(c with { MaxGap = TrouserGap })], Genitals, noCover: true, over: "AND_ArmorBottom"),
        .. Enumerable.Range(0, Thong().Count).SelectMany(form => Layer("AND_Thong", "AND_Thong_Male", (sex, c) => [Covered(Regions.Genitals, Genitals(sex), 0.6, c), OnCrotch(Regions.Genitals, sex), .. Thong(c)[form]], Genitals, noCover: true, over: "AND_ArmorBottom")),
        .. Layer("AND_CString", "AND_BananaHammock", (sex, c) => [Covered(Regions.Genitals, Genitals(sex), 0.6, c), OnCrotch(Regions.Genitals, sex), .. CStringBack(c), .. sex == MaleFemaleGender.Female ? [Open(Regions.LeftHip, LeftHip, 0.1, c), Open(Regions.RightHip, RightHip, 0.1, c)] : Array.Empty<MeshShapeTerm>()], Genitals, over: "AND_ArmorBottom"),
        // worn but covering nothing: a frame round the breasts, a top that leaves them out, a bottom open at crotch and rear, crotchless panties
        // on the breasts but not hiding them: a nipple left bare, as a top pulled up off them or a strap across them leaves it
        .. NippleOpen(Any).Select(open => Female("AND_Bra_NoCover", [open, Covered(Regions.Breasts, Breasts, FrameOnBreasts, Any), .. NoCoverBack()])),
        Male("AND_Bra_NoCover_Male", [BreastsBare(MaleFemaleGender.Male, 0.1, Any), .. NoCoverBack()]),
        .. ForEach("AND_ArmorTop_NoCover", "AND_ArmorTop_NoCover_Male", sex => [BreastsBare(sex, 0.2, Any), Covered(Regions.ChestBackClose, ChestBack, 0.6, CloseCloth)]),
        .. ForEach("AND_ArmorBottom_NoCover", "AND_ArmorBottom_NoCover_Male", sex => [Covered(Regions.LeftHip, LeftHip, 0.8, Any), Covered(Regions.RightHip, RightHip, 0.8, Any), Open(Regions.Genitals, Genitals(sex), 0.1, Any), Open(Regions.Rear, ButtLowerHalf, 0.1, Any)]),
        .. ForEach("AND_Underwear_NoCover", "AND_Underwear_NoCover_Male", sex => [Covered(Regions.LeftHip, LeftHip, 0.3, Any), Covered(Regions.RightHip, RightHip, 0.3, Any), Open(Regions.Genitals, Genitals(sex), 0.1, Any), FullBack(Any), Open(Regions.RearHanging, ButtLowerHalfOuter, 0.5, Any), .. HighThighsBare(Any), Open(Regions.Body, Body, UnderwearBody, Any)]),
        .. ForEach("AND_Thong_NoCover", "AND_Thong_NoCover_Male", sex => [Covered(Regions.LeftHip, LeftHip, 0.3, Any), Covered(Regions.RightHip, RightHip, 0.3, Any), Open(Regions.Genitals, Genitals(sex), 0.1, Any), .. ThongBack(Any), Open(Regions.Body, Body, UnderwearBody, Any)]),
        // curtains: cloth hanging over whatever is worn beneath. Panels open at a side or slit up the middle; a skirt closed
        // round the thighs only while short enough to fly up
        .. Hanging("AND_PelvicCurtain", UnderFront, Regions.FrontHanging, PelvisFrontOuter, slit: true),
        .. Hanging("AND_AssCurtain", UnderRear, Regions.RearHanging, ButtLowerHalfOuter),
        .. Curtain("AND_Miniskirt", _ => [Covered(Regions.FrontHanging, PelvisFrontOuter, 0.5, Any), Covered(Regions.RearHanging, ButtLowerHalfOuter, 0.5, Any), Covered(Regions.LeftOuterThigh, LeftOuterThigh, 0.5, Any), Covered(Regions.RightOuterThigh, RightOuterThigh, 0.5, Any), Within(Leg.Left.PanelHem(Any), 0, Math.BitDecrement(CurtainHem))], _ => PelvisFrontOuter),
        // strips over the breasts hanging free below them, open at the sides or with nothing round the back, as a halter
        // tied at the neck has; however little they cover, that is only flash risk
        .. Curtain("AND_ChestCurtain", sex => sex == MaleFemaleGender.Female
            ? [Covered(Regions.BreastsFronts, BreastFronts, 0.1, Any), Covered(Regions.UnderTheBreastsHanging, BreastUndersides, 0.3, HangingCloth), Open(Regions.ChestBack, ChestBack, BareBack, Any)]
            : [Covered(Regions.ChestHanging, ChestFront, 0.6, HangingCloth), Open(Regions.LeftSide, ChestLeftSide, 0.3, Any), Open(Regions.RightSide, ChestRightSide, 0.3, Any)], sex => sex == MaleFemaleGender.Female ? BreastFronts : ChestFront, over: "AND_ArmorTop"),
        .. Curtain("AND_ChestCurtain", sex => sex == MaleFemaleGender.Female
            ? [Covered(Regions.BreastsFronts, BreastFronts, 0.1, Any), Covered(Regions.UnderTheBreastsHanging, BreastUndersides, 0.3, HangingCloth), Open(Regions.BreastsOuterSides, BreastOuterSides, 0.5, Any)]
            : [Covered(Regions.ChestHanging, ChestFront, 0.6, HangingCloth), Open(Regions.LeftSide, ChestLeftSide, 0.3, Any), Open(Regions.RightSide, ChestRightSide, 0.3, Any)], sex => sex == MaleFemaleGender.Female ? BreastFronts : ChestFront, over: "AND_ArmorTop"),
        // a skirt so short it covers nothing that matters: round the hips, not over the genitals or rear
        .. ForEach("AND_Microskirt", "AND_Microskirt_Male", sex => [Covered(Regions.LeftHip, LeftHip, 0.8, Any), Covered(Regions.RightHip, RightHip, 0.8, Any), Covered(Regions.PelvisFront, PelvisFront, 0.5, Any), Open(Regions.Genitals, Genitals(sex), 0.25), Open(Regions.Rear, ButtLowerHalf, 0.25), Open(Regions.InnerThigh(Leg.Left), Leg.Left.InnerThigh, 0.3, Any)]),
        // pasties: patches over the nipples, or the vulva alone with nothing between the thighs or behind
        .. ForEach("AND_NipplePasties", "AND_NipplePasties_Male", _ => Pasties(ClothFilter.Visible)),
        // or on a band of armor round the chest, unless it is a bra or top, which covers what pasties do
        Female("AND_NipplePasties", PastiesOnArmor(ClothFilter.Visible)) with { Outranked = ["AND_Bra", "AND_BraT_Low", "AND_BraT", "AND_BraT_High", "AND_ArmorTop"] },
        Female("AND_VaginaPasties", [Covered(Regions.Genitals, Vulva, 0.6, ClothFilter.Visible), Open(Regions.BetweenThighs, BetweenThighs, 0.1, ClothFilter.Visible), Open(Regions.Cleft, ButtCleft, 0.05, ClothFilter.Visible), Open(Regions.LeftHip, LeftHip, 0.05, ClothFilter.Visible), Open(Regions.RightHip, RightHip, 0.05, ClothFilter.Visible), Open(Regions.Body, Body, 0.03, ClothFilter.Visible)]),
        // how much of the body is covered; a body slot piece hiding nothing is nearly naked if it covers some of the torso, effectively if none
        .. ForEach("AND_CoversAll", "AND_CoversAll_Male", _ => [Covered(Regions.Body, Body, 0.95)]),
        .. Naked("AND_NearlyNaked", "AND_NearlyNaked_Male", Within(Torso(ClothFilter.Visible), NakedTorso, NearlyNakedTorso)),
        .. Naked("AND_EffectivelyNaked", "AND_EffectivelyNaked_Male", Within(Torso(ClothFilter.Visible), 0, Math.BitDecrement(NakedTorso))),
        // a skirt or panel flashes the more often the shorter it hangs
        .. HemFlash("Pelvic", UnderFront, ["AND_PelvicCurtain", "AND_PelvicCurtainT", "AND_Miniskirt", "AND_MiniskirtT"]),
        .. HemFlash("Ass", UnderRear, ["AND_AssCurtain", "AND_AssCurtainT", "AND_Miniskirt", "AND_MiniskirtT"]),
        // a curtain over the breasts flashes when skin shows that close to straight under it: the narrower the gap, the higher the risk
        .. Flash("Chest", new BodyPoint(BodyRegion.Belly, 1), new Aim(0, 70), ["AND_ChestCurtain", "AND_ChestCurtainT"]),
    ];

    // the crotch, rear and hips below the belt, closed under the crotch and round the tops of the thighs as pants are, not
    // panties under panels, or a skirt closed round the thighs too long to fly up
    private static MeshShapeTerm[] ArmorBottom(ClothFilter c, bool skirt) =>
    [
        Covered(Regions.PelvisFront, PelvisFrontUnderBelt, 0.8, c), Covered(Regions.PelvisBack, Rear, 0.8, c),
        Covered(Regions.LeftHip, LeftHipUnderBelt, 0.8, c), Covered(Regions.RightHip, RightHipUnderBelt, 0.8, c),
        .. skirt
            ? (MeshShapeTerm[])[.. ClearOfLegs(c, Leg.Left, Leg.Right), Covered(Regions.LeftOuterThigh, LeftOuterThigh, 0.5, c), Covered(Regions.RightOuterThigh, RightOuterThigh, 0.5, c), Within(Leg.Left.PanelHem(c), CurtainHem, 1)]
            : [Covered(Regions.PelvisBelow, PelvisBelow, 0.8, c), Covered(Regions.BetweenThighs, BetweenThighs, 0.8, c), .. new[] { Leg.Left, Leg.Right }.Select(leg => Covered(Regions.HighThigh(leg), leg.AroundThigh(0.1f), TrouserLegs, c with { MaxGap = TrouserGap }))],
    ];

    // the least of the breasts a top down the front over the belly covers, the nipples hidden
    private const double OnePieceBreasts = 0.5;

    // the most of the chest's back a top with nothing round it covers
    private const double BareBack = 0.05;

    // how much of the top of each thigh a trouser leg covers, and the most it stands off the skin, where a panel hangs
    private const double TrouserLegs = 0.5;
    private const double TrouserGap = 2;

    // a bra's band lies on the back, a pauldron or mantle stands off it
    private const double OnTheBack = 2;

    // the least of the breasts a frame round them, or a top pulled up off them, still lies on
    private const double FrameOnBreasts = 0.05;

    private static MeshShapeTerm[] NoCoverBack() => [Within(new CoverageShare(Regions.ChestBack, ChestBack, Any), 0.05, 0.5), Open(Regions.Body, Body, UnderwearBody, Any)];

    // either nipple less than a bra hides it
    private static MeshShapeTerm[] NippleOpen(ClothFilter cloth) =>
        [Open(Regions.LeftNipple, LeftNipple, Math.BitDecrement(NipplesHidden), cloth), Open(Regions.RightNipple, RightNipple, Math.BitDecrement(NipplesHidden), cloth)];

    // how much of each nipple a bra hides, and the least of the breasts it covers, however small its cups
    private const double NipplesHidden = 0.75;
    private const double BraBreasts = 0.15;

    // the least of a man's chest a bra covers
    private const double BraChest = 0.3;

    // the most of the breasts an outfit hiding nothing covers
    private const double BreastsBare = 0.3;

    // how steep a look under it a curtain hides at least: a plate ending at the crotch hides none below it
    private const double Hangs = 0.3;

    // how far down the leg a skirt closed round the thighs hangs before it is too long to fly up and flash
    private const double CurtainHem = 0.2;

    // the share of the torso a piece covering nothing at all may still catch, and the most a nearly naked one covers
    private const double NakedTorso = 0.01;
    private const double NearlyNakedTorso = 0.5;

    private static IEnumerable<MeshShapeRule> Naked(string female, string male, MeshShapeTerm torso) =>
        Sexes.SelectMany(sex => Bare(sex).Select(bare => sex == MaleFemaleGender.Female ? Female(female, [torso, .. bare]) : Male(male, [torso, .. bare])));

    // nothing hidden, each way it can be so: neither genitals nor most of the breasts with a nipple left bare, or a man's chest
    private static IEnumerable<MeshShapeTerm[]> Bare(MaleFemaleGender sex) =>
        sex == MaleFemaleGender.Female
            ? NippleOpen(ClothFilter.Visible).Select(open => (MeshShapeTerm[])[Open(Regions.Genitals, Vulva, 0.25, ClothFilter.Visible), Open(Regions.Breasts, Breasts, Math.BitDecrement(BreastsBare), ClothFilter.Visible), open])
            : [[Open(Regions.Genitals, Groin, 0.25, ClothFilter.Visible), BreastsBare(sex, 0.25, ClothFilter.Visible)]];

    // the keyword, its see-through grades, and where it has one, its no-cover form for cloth nearly all see-through; under
    // an outranking keyword, none
    private static IEnumerable<MeshShapeRule> Layer(string female, string male, Func<MaleFemaleGender, ClothFilter, MeshShapeTerm[]> terms, Func<MaleFemaleGender, MeshShapeCheck> key, bool noCover = false, string? over = null) =>
        from sex in Sexes
        let keyword = sex == MaleFemaleGender.Female ? female : male
        let outranked = over is null ? null : (string[])[sex == MaleFemaleGender.Female ? over : over + "_Male"]
        from rule in new[]
        {
            new MeshShapeRule(keyword, sex, [.. terms(sex, ClothFilter.Opaque), SeeThrough(Regions.Cloth, key(sex), 0, Math.BitDecrement(0.2))]),
            Graded(keyword, "T_Low", sex, terms(sex, Any), key(sex), 0.2, 0.4),
            Graded(keyword, "T", sex, terms(sex, Any), key(sex), 0.4, 0.65),
            Graded(keyword, "T_High", sex, terms(sex, Any), key(sex), 0.65, 0.85),
        }.Concat(noCover ? [new MeshShapeRule(Suffixed(keyword, "_NoCover"), sex, [.. terms(sex, Any), SeeThrough(Regions.Cloth, key(sex), 0.85, 1)])] : [])
        select rule with { Outranked = outranked };

    // a curtain hanging past the crotch: a panel off the body open at either side, or where it has one, a skirt closed at
    // both slit up the middle onto the crotch, part of the panel hanging there and the rest past the knee, as trousers and
    // a short dress closed all round are not
    private static IEnumerable<MeshShapeRule> Hanging(string female, CoverageHem under, string hanging, MeshShapeCheck key, bool slit = false) =>
        from terms in new MeshShapeTerm[][]
        {
            [Covered(hanging, key, 0.5, Any), Open(Regions.LeftOuterThigh, LeftOuterThigh, 0.5, Any)],
            [Covered(hanging, key, 0.5, Any), Open(Regions.RightOuterThigh, RightOuterThigh, 0.5, Any)],
            [Within(new CoverageShare(hanging, key, Any), SlitPanel, Math.BitDecrement(0.5)), Within(under, 0, SlitTop), Within(Leg.Left.PanelHem(Any), SlitSkirt, 1), Open(Regions.BetweenThighs, BetweenThighs, 0.5, Any), Covered(Regions.LeftOuterThigh, LeftOuterThigh, 0.5, Any), Covered(Regions.RightOuterThigh, RightOuterThigh, 0.5, Any)],
        }.Take(slit ? 3 : 2)
        from rule in Curtain(female, _ => [Within(under, Hangs, 1), .. terms], _ => key)
        select rule;

    // the least of the front a panel slit up the middle covers, as cloth on the body covers less hanging there
    private const double SlitPanel = 0.25;

    // the steepest look under it the panel above a slit hides, and how far down the leg the skirt beside the slit reaches
    private const double SlitTop = 0.8;
    private const double SlitSkirt = 0.5;

    // a curtain, and its one see-through form; men's end in _Male. Over an opaque bottom or top, which covers all it
    // could, it is left unsaid, as the game would have it flash showing nothing
    private static IEnumerable<MeshShapeRule> Curtain(string female, Func<MaleFemaleGender, MeshShapeTerm[]> terms, Func<MaleFemaleGender, MeshShapeCheck> key, string over = "AND_ArmorBottom") =>
        from sex in Sexes
        let keyword = sex == MaleFemaleGender.Female ? female : female + "_Male"
        let outranked = (string[])[sex == MaleFemaleGender.Female ? over : over + "_Male"]
        from rule in new[]
        {
            new MeshShapeRule(keyword, sex, [.. terms(sex), SeeThrough(Regions.Cloth, key(sex), 0, Math.BitDecrement(0.2))], Outranked: outranked),
            new MeshShapeRule(Suffixed(keyword, "T"), sex, [.. terms(sex), SeeThrough(Regions.Cloth, key(sex), 0.2, 1)], Outranked: outranked),
        }
        select rule;

    // a see-through grade, up to but not including the next one's
    private static MeshShapeRule Graded(string keyword, string grade, MaleFemaleGender sex, MeshShapeTerm[] terms, MeshShapeCheck key, double atLeast, double below) =>
        new(Suffixed(keyword, grade), sex, [.. terms, SeeThrough(Regions.Cloth, key, atLeast, Math.BitDecrement(below))]);

    // a variant keyword: men's keep _Male at the end
    private static string Suffixed(string keyword, string suffix) =>
        keyword.EndsWith("_Male", StringComparison.Ordinal) ? keyword[..^5] + suffix + "_Male" : keyword + suffix;

    private static IEnumerable<MeshShapeRule> ForEach(string female, string male, Func<MaleFemaleGender, MeshShapeTerm[]> terms, RecordTest? requires = null) =>
        [Female(female, terms(MaleFemaleGender.Female), requires), Male(male, terms(MaleFemaleGender.Male), requires)];

    private static IEnumerable<MeshShapeRule> HemFlash(string part, CoverageHem hem, string[] curtains) =>
        from sex in Sexes
        let male = sex == MaleFemaleGender.Male ? "_Male" : ""
        let requires = RecordTest.AnyKeyword([.. curtains.Select(c => c + male)])
        from i in Enumerable.Range(0, FlashHems.Length)
        let to = i + 1 < FlashHems.Length ? Math.BitDecrement(FlashHems[i + 1].From) : 1
        select new MeshShapeRule($"AND_{part}FlashRisk{FlashHems[i].Level}{male}", sex, [Within(hem, FlashHems[i].From, to)], requires);

    // risk by the narrowest of the rings of 5, 10 and 20 degrees round straight under the curtain where skin shows
    private static IEnumerable<MeshShapeRule> Flash(string part, BodyPoint origin, Aim aim, string[] curtains) =>
        from sex in Sexes
        let male = sex == MaleFemaleGender.Male ? "_Male" : ""
        let requires = RecordTest.AnyKeyword([.. curtains.Select(c => c + male)])
        let ring = (Func<int, CoverageShare>)(degrees => new CoverageShare(Regions.Degrees(degrees), FlashRing(origin, aim, degrees)))
        from rule in new (string Level, MeshShapeTerm[] Terms)[]
        {
            ("Ultra", new[] { Under(ring(5), 0.2) }),
            ("Extreme", new[] { Within(ring(5), 0.2, Math.BitDecrement(0.5)) }),
            ("High", new[] { Within(ring(5), 0.5, 1), Under(ring(10), 0.5) }),
            ("", new[] { Within(ring(5), 0.5, 1), Within(ring(10), 0.5, 1), Under(ring(20), 0.5) }),
            ("Low", new[] { Within(ring(5), 0.5, 1), Within(ring(10), 0.5, 1), Within(ring(20), 0.5, 1) }),
        }
        select new MeshShapeRule($"AND_{part}FlashRisk{rule.Level}{male}", sex, rule.Terms, requires);
}
