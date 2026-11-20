// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Patchers.Kit;
using static PatchStudio.Patchers.Kit.BodyChecks;
using static PatchStudio.Patchers.Kit.Garments;
using static PatchStudio.Patchers.Kit.Terms;

namespace PatchStudio.Patchers.Sakr;

/// <summary>SAKR tags that follow from what an armor covers. First guesses at shares and distances, to be tuned against real outfits.</summary>
/// <remarks>
/// SAKR tags a garment's shape and its sheerness apart, so pants, which take in pantyhose, count see-through cloth; skirts count
/// opaque cloth, so stockings under them are not taken for their length. Its male keywords are only those its catalogue has.
/// </remarks>
internal static class CoverageRules
{
    private static readonly ClothFilter Worn = new(ClothOpacity.Any);

    // declared before the rules, which read it as they are built
    private static readonly HashSet<string> Catalogued = [.. SakrCatalog.All.Select(k => k.EditorId)];

    // cloth this close to the skin all round is worn tight; a tight top stands a little further off over the chest as a whole
    private const double Tight = 0.6;
    private const double TightOverChest = 0.8;

    // pants legs this close above the knee are fitted there, flaring below it or not; legs ending above it go by the seat
    private const double TightLeg = 1.25;

    // this much of each nipple covered, it is not bare
    private const double NipplesCoveredShare = 0.25;

    // the buttocks' top this covered, pants are hot pants; less, a thong's strip
    private const double ThongTop = 0.5;

    private static readonly CoverageTerm SkirtButtocksCovered = Covered(Regions.Buttocks, Buttocks, ButtocksCovered, Worn);
    private static readonly CoverageTerm SkirtButtocksBare = Open(Regions.Buttocks, Buttocks, ButtocksCovered, Worn);

    // this much of a top's cloth sheer, the sheer cloth is the top
    private const double MostlySheer = 0.8;

    // a heel this high is no longer flat
    private const double HighHeel = 2;

    // see-through enough to read as sheer
    private const double Sheer = 0.3;

    // the buttocks' skin this covered is all of it, the bottom not showing
    private const double ButtocksCovered = 0.8;

    // Fallout 4's armor slots, torso to right leg, over its underarmor's
    private static readonly int[] ArmorSlots = [41, 42, 43, 44, 45];

    // the armor layer, by the game's armor keyword on a piece worn in an armor slot; underarmor and clothes carry the
    // keyword too
    private static readonly RecordTest ArmorRecord = new(
        Strings.ArmorInArmorSlot,
        r => r.HasKeyword("ObjectTypeArmor") && r.BipedSlots is { } slots && ArmorSlots.Any(slots.Contains));

    // or by its shape: standing well off the chest and modelled solid, as plates and vests are and cloth, a single sheet,
    // is not
    private static readonly CoverageTerm[] ArmorShape = [Covered(Regions.Chest, Chest, 0.3, Worn), OffSkin(Regions.Chest, Chest, 1, double.PositiveInfinity), Solid(Regions.Chest, Chest, 0.25)];

    // sleeved, or down over the pelvis, as coats, jackets and one-piece outfits are and an armor chest piece, its arms and
    // legs worn apart, is not
    private static readonly CoverageTerm[][] Clothes =
        [[Covered(Regions.LeftUpperArm, LeftUpperArm, 0.3), Covered(Regions.RightUpperArm, RightUpperArm, 0.3)], [Covered(Regions.Pelvis, Pelvis, 0.8, Worn)]];

    // short of the armor shape in any one way, or shaped as clothes
    private static readonly CoverageTerm[][] NotArmor = [.. ArmorShape.Select(t => new[] { Short(t) }), .. Clothes, [SeeThrough(Regions.Chest, Chest, 0.2, 1)]];

    // none of the clothes' shapes: each a term short of it
    private static readonly CoverageTerm[][] NotClothes =
        [.. from sleeve in Clothes[0] from pelvis in Clothes[1] select new[] { Short(sleeve), Short(pelvis) }];

    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        // sleeveless, or a tube top
        .. Clothing(Shaped("sakr_kwd_topTagTankTop", (sex, cloth) => [.. Top(sex, cloth), Under(Regions.Shoulders, Shoulders, 0.5, cloth)])),
        .. Clothing(Shaped("sakr_kwd_topTagHalterTop", (sex, cloth) => [.. Top(sex, cloth), Under(Regions.Back, ChestBack, 0.5, cloth)])),
        .. Clothing(Shaped("sakr_kwd_topTagCropTop", (sex, cloth) => [.. Top(sex, cloth), Open(Regions.Belly, BellyFront, 0.3, cloth)])),
        // open at the sides, or so short beneath that the breasts' undersides show
        .. Clothing(ShapedFemale("sakr_kwd_topTagSideBoob", cloth => [.. Top(MaleFemaleGender.Female, cloth), Open(Regions.LeftSide, ChestLeftSide, 0.3, cloth), Open(Regions.RightSide, ChestRightSide, 0.3, cloth)])),
        .. Clothing(Female("sakr_kwd_topTagSideBoob", [.. Top(MaleFemaleGender.Female, Worn), Open(Regions.UnderTheBreasts, BreastUndersides, 0.3, Worn)])),
        .. Clothing(ShapedFemale("sakr_kwd_topTagSideBoob", cloth => [.. Top(MaleFemaleGender.Female, cloth), Under(Regions.BreastsSides, BreastSides, 0.7, cloth)])),
        .. Clothing(Shaped("sakr_kwd_topTagTight", (sex, cloth) => [.. Top(sex, cloth), .. sex == MaleFemaleGender.Female ? [OffSkin(Regions.Chest, Chest, 0, TightOverChest)] : new[] { Covered(Regions.ChestBack, ChestBack, 0.6, cloth), OffSkin(Regions.ChestFront, ChestFront, 0, Tight), OffSkin(Regions.ChestBack, ChestBack, 0, Tight) }])),
        .. Clothing(Both("sakr_kwd_topTagSheer", sex => [.. Top(sex, Worn), SeeThrough(Regions.Chest, sex == MaleFemaleGender.Female ? Breasts : ChestFront, Sheer, 1)])),
        // how far down the breastbone the neckline stays open: none, between the breasts, or past the nipples
        // between the steps of a sixth it is measured in
        .. Clothing(ShapedFemale("sakr_kwd_topFull", cloth => [.. Top(MaleFemaleGender.Female, cloth), Within(Cleavage, 0, 0.25)])),
        .. Clothing(ShapedFemale("sakr_kwd_topCleavage", cloth => [.. Top(MaleFemaleGender.Female, cloth), Within(Cleavage, 0.25, 0.58)])),
        .. Clothing(ShapedFemale("sakr_kwd_topLowCutCleavage", cloth => [.. Top(MaleFemaleGender.Female, cloth), Within(Cleavage, 0.58, 1)])),
        .. Clothing(Male("sakr_kwd_topFull_MALE", [Covered(Regions.ChestFront, ChestFront, 0.8), Covered(Regions.ChestBack, ChestBack, 0.6), Covered(Regions.Belly, BellyFront, 0.8)])),
        .. Clothing(Male("sakr_kwd_topBreast_MALE", [Covered(Regions.ChestFront, ChestFront, 0.8), Open(Regions.Belly, BellyFront, 0.3)])),
        .. Clothing(Male("sakr_kwd_topSmallCoverage_MALE", [Covered(Regions.ChestFront, ChestFront, 0.1), Open(Regions.ChestFront, ChestFront, 0.5)])),
        .. Clothing(Male("sakr_kwd_topTagFrontTorso_MALE", [Covered(Regions.ChestFront, ChestFront, 0.8), Open(Regions.ChestBack, ChestBack, 0.2)])),
        // armor pieces: most of the upper body, the breasts only, or barely the nipples
        .. ArmorTop("sakr_kwd_armorTopFull", sex => [.. Front(sex), Covered(Regions.ChestBack, ChestBack, 0.6), Covered(Regions.Belly, BellyFrontWhole, 0.6)]),
        .. ArmorTop("sakr_kwd_armorTopBreast", sex => [.. Front(sex), Under(Regions.Belly, BellyFrontWhole, 0.6)]),
        .. ArmorTop("sakr_kwd_armorTopLewd", sex => sex == MaleFemaleGender.Female ? [Within(new CoverageShare(Regions.Breasts, Breasts, Worn), 0.05, 0.4)] : [Covered(Regions.ChestFront, ChestFront, 0.05), Open(Regions.ChestFront, ChestFront, 0.4)]),
        // most of the legs, the butt and groin only, or barely the groin
        .. ArmorBottom("sakr_kwd_armorBottomFull", (_, leg) => [Within(leg.Hem(Worn), 0.5, 1)]),
        .. ArmorBottom("sakr_kwd_armorBottomButt", (sex, leg) => [Covered(Regions.Crotch, Genitals(sex), 0.6), Covered(Regions.Rear, Rear, 0.8), Within(leg.Hem(Worn), 0, 0.3)]),
        .. ArmorBottom("sakr_kwd_armorBottomLewd", (sex, leg) => [Covered(Regions.Crotch, Genitals(sex), 0.3), Open(Regions.Buttocks, Buttocks, 0.35, Worn), Within(leg.Hem(Worn), 0, 0.15)]),
        // as SAKR describes them: long to the knee or below; shorts bare much of the thigh but cover the buttocks; hot pants
        // so short the bottom of the buttocks shows; the hem in steps of 0.1 from 0.05, the knee at 0.5
        .. EitherLeg("sakr_kwd_pantsLong", (sex, leg) => [.. Pants(sex, leg, Worn), Within(leg.Hem(Worn), 0.45, 1)]),
        .. EitherLeg("sakr_kwd_pantsShorts", (sex, leg) => [.. Shorts(sex, Worn), Within(leg.Hem(Worn), 0, 0.35), Covered(Regions.Buttocks, Buttocks, ButtocksCovered, Worn)]),
        .. EitherLeg("sakr_kwd_pantsHotPants", (sex, leg) => [.. HotPants(sex, leg, Worn), Covered(Regions.ButtocksTop, ButtUpperHalf, ThongTop, Worn)]),
        // cover in front and none behind, with some of the belly as a panty has not
        .. EitherLeg("sakr_kwd_pantsThong", (sex, leg) => [Covered(Regions.Crotch, Genitals(sex), 0.8, Worn), Open(Regions.Rear, ButtLowerHalf, 0.35, Worn), Within(leg.Hem(Worn), 0, 0.15), Covered(Regions.Belly, BellyFront, 0.2, Worn), Under(Regions.ButtocksTop, ButtUpperHalf, ThongTop, Worn)]),
        .. EitherLeg("sakr_kwd_pantsTagTight", (sex, leg) => [.. Pants(sex, leg, Worn), Within(leg.Hem(Worn), 0.25, 1), OffSkin(Regions.Cleft, ButtCleftLow, 0, 1), OffSkin(Regions.LowThigh(leg), leg.AroundThigh(0.85f), 0, TightLeg) with { HoldsUnknown = true }]),
        .. EitherLeg("sakr_kwd_pantsTagSheer", (sex, leg) => [.. Pants(sex, leg, Worn), Within(leg.Hem(Worn), 0.25, 1), SeeThrough(Regions.MidThigh(leg), leg.AroundThigh(0.5f), Sheer, 1)]),
        // long to the knee or below; short well below the buttocks; mini barely covering them; micro showing their bottom
        // a skirt round the hips, or panels before and behind with a hip bared by a slit
        .. SkirtLengths(leg => Skirt(leg), leg => leg.Hem()),
        .. SkirtLengths(leg => [.. PanelSkirt(leg), Under(Regions.LeftHip, LeftHip, 0.4)], leg => leg.PanelHem()),
        .. SkirtLengths(leg => [.. PanelSkirt(leg), Under(Regions.RightHip, RightHip, 0.4)], leg => leg.PanelHem()),
        .. EitherLeg("sakr_kwd_skirtTagTight", (_, leg) => [.. Skirt(leg), Within(leg.Hem(), 0.15, 1), OffSkin(Regions.HighThigh(leg), leg.AroundThigh(0.1f), 0, Tight)]),
        // a slit up to a bared hip rated as a tight skirt is
        .. EitherLeg("sakr_kwd_skirtTagTight", (_, leg) => [.. PanelSkirt(leg), Under(Regions.Hip(leg), leg.Hip, 0.4)]),
        .. EitherLeg("sakr_kwd_skirtTagSheer", (_, leg) => [.. Skirt(leg, Worn), Within(leg.Hem(Worn), 0.15, 1), SeeThrough(Regions.HighThigh(leg), leg.AroundThigh(0.1f), Sheer, 1)]),
        // how much of the breasts' skin is covered, and not the belly as a top would
        Female("sakr_kwd_braNormal", [.. Bra(0.6, 1, Worn)]),
        Female("sakr_kwd_braBikini", [.. Bra(0.25, 0.6, Worn)]),
        Female("sakr_kwd_braMicroBikini", [.. Bra(0.02, 0.25, Worn)]),
        Female("sakr_kwd_braTagSheer", [.. Bra(0.05, 1, Worn), SeeThrough(Regions.Breasts, Breasts, Sheer, 1)]),
        // the crotch covered and not the thighs or belly; then how much of the buttocks, or of a strip across them
        .. EitherLeg("sakr_kwd_pantyNormal", (sex, leg) => [.. Panty(sex, leg, Worn), FullBack(Worn)]),
        .. Thong(Worn).SelectMany(back => EitherLeg("sakr_kwd_pantyThong", (sex, leg) => [.. Panty(sex, leg, Worn), .. back])),
        .. EitherLeg("sakr_kwd_pantyGString", (sex, leg) => [.. Panty(sex, leg, Worn), .. StringBack(Worn)]),
        .. EitherLeg("sakr_kwd_pantyTagSheer", (sex, leg) => [.. Panty(sex, leg, Worn), SeeThrough(Regions.Crotch, Genitals(sex), Sheer, 1)]),
        // knee-high, boots included as SAKR's own example has it, with nothing between the thighs as pantyhose, which are pants, have
        .. EitherLeg("sakr_kwd_stockingsLong", (_, leg) => KneeHigh(leg)),
        .. EitherLeg("sakr_kwd_stockingsTagSheer", (_, leg) => [.. KneeHigh(leg), SeeThrough(Regions.Calf(leg), leg.AroundCalf(0.5f), Sheer, 1)]),
        // by the shoe's shape and by what a heels framework records, each given beside the other so a mismatch shows
        .. Heels("sakr_kwd_shoesHighHeels", (HighHeel, 7.9), (HighHeel, 7.9)),
        .. Heels("sakr_kwd_shoesKillerHeels", (8, double.PositiveInfinity), (8, double.PositiveInfinity)),
    ];

    private static CoverageRule Female(string keyword, CoverageTerm[] terms) => new(keyword, MaleFemaleGender.Female, terms);

    private static CoverageRule Male(string keyword, CoverageTerm[] terms) => new(keyword, MaleFemaleGender.Male, terms);

    // either leg decides; the other's measurements are given beside it, so a mismatch shows
    private static IEnumerable<CoverageRule> EitherLeg(string keyword, Func<MaleFemaleGender, Leg, CoverageTerm[]> terms, RecordTest? requires = null) =>
        from pair in Leg.Both
        from sex in new[] { MaleFemaleGender.Female, MaleFemaleGender.Male }
        where Catalogued.Contains(Sexed(keyword, sex))
        select new CoverageRule(Sexed(keyword, sex), sex, terms(sex, pair.Measured), requires, terms(sex, pair.Other));

    // the legs a length apart by more than a step, one length longer than the shorter side
    private static IEnumerable<CoverageRule> SkirtLengths(Func<Leg, CoverageTerm[]> shape, Func<Leg, CoverageHem> hem) =>
    [
        .. LegPair("sakr_kwd_skirtLong", (leg, other) => [.. shape(leg), Within(hem(leg), 0.4, 1), Within(hem(other), 0.4, 1)]),
        .. LegPair("sakr_kwd_skirtLong", (leg, other) => [.. shape(leg), Within(hem(leg), 0.15, 0.35), Within(hem(other), 0.5, 1)]),
        .. LegPair("sakr_kwd_skirtShort", (leg, other) => [.. shape(leg), Within(hem(leg), 0.15, 0.35), Within(hem(other), 0.15, 0.45)]),
        .. LegPair("sakr_kwd_skirtShort", (leg, other) => [.. shape(leg), Within(hem(leg), 0, 0.1), SkirtButtocksCovered, Within(hem(other), 0.25, 1)]),
        .. LegPair("sakr_kwd_skirtMini", (leg, other) => [.. shape(leg), Within(hem(leg), 0, 0.1), SkirtButtocksCovered, Within(hem(other), 0, 0.2)]),
        .. LegPair("sakr_kwd_skirtMini", (leg, other) => [.. shape(leg), Within(hem(leg), 0, 0.1), SkirtButtocksBare, Within(hem(other), 0.25, 1)]),
        .. LegPair("sakr_kwd_skirtMicro", (leg, other) => [.. shape(leg), Within(hem(leg), 0, 0.1), SkirtButtocksBare, Within(hem(other), 0, 0.2)]),
    ];

    // both legs at once, each in turn the one named first
    private static IEnumerable<CoverageRule> LegPair(string keyword, Func<Leg, Leg, CoverageTerm[]> terms) =>
        from pair in Leg.Both
        from sex in new[] { MaleFemaleGender.Female, MaleFemaleGender.Male }
        where Catalogued.Contains(Sexed(keyword, sex))
        select new CoverageRule(Sexed(keyword, sex), sex, terms(pair.Measured, pair.Other));

    private static IEnumerable<CoverageRule> Both(string keyword, Func<MaleFemaleGender, CoverageTerm[]> terms, RecordTest? requires = null) =>
        from sex in new[] { MaleFemaleGender.Female, MaleFemaleGender.Male }
        where Catalogued.Contains(Sexed(keyword, sex))
        select new CoverageRule(Sexed(keyword, sex), sex, terms(sex), requires);

    // a top's shape by its opaque cloth, a sheer layer over it not being the top; one nearly all sheer by its sheer cloth,
    // which is
    private static IEnumerable<CoverageRule> Shaped(string keyword, Func<MaleFemaleGender, ClothFilter?, CoverageTerm[]> terms) =>
        [.. Both(keyword, sex => terms(sex, null)), .. Both(keyword, sex => [.. terms(sex, Worn), BreastsMostlySheer(sex, MostlySheer)])];

    private static IEnumerable<CoverageRule> ShapedFemale(string keyword, Func<ClothFilter?, CoverageTerm[]> terms) =>
        [Female(keyword, terms(null)), Female(keyword, [.. terms(Worn), BreastsMostlySheer(MaleFemaleGender.Female, MostlySheer)])];

    // SAKR's tops are its clothing layer, worn under armor: a piece shaped as armor is not one
    private static IEnumerable<CoverageRule> Clothing(params IEnumerable<CoverageRule> rules) =>
        from rule in Covering(rules)
        from clothing in NotArmor
        select rule with { Terms = [.. rule.Terms, .. clothing] };

    // a woman's top or armor top covers the nipples
    private static IEnumerable<CoverageRule> Covering(IEnumerable<CoverageRule> rules) =>
        rules.Select(r => r.Sex == MaleFemaleGender.Female ? r with { Terms = [.. r.Terms, .. NipplesCovered(NipplesCoveredShare, Worn)] } : r);

    private static CoverageTerm Short(CoverageTerm term) => term with { AtLeast = 0, AtMost = Math.BitDecrement(term.AtLeast), HoldsUnknown = true };

    private static IEnumerable<CoverageRule> ArmorTop(string keyword, Func<MaleFemaleGender, CoverageTerm[]> terms) =>
        Covering([.. Both(keyword, terms, ArmorRecord), .. NotClothes.SelectMany(plain => Both(keyword, sex => [.. terms(sex), .. ArmorShape, .. plain]))]);

    private static IEnumerable<CoverageRule> ArmorBottom(string keyword, Func<MaleFemaleGender, Leg, CoverageTerm[]> terms) => EitherLeg(keyword, terms, ArmorRecord);

    private static CoverageTerm[] KneeHigh(Leg leg) =>
        [Covered(Regions.Calf(leg), leg.AroundCalf(0.5f), 0.6, Stocking), Open(Regions.InnerThighsTop, InnerThighsTop, 0.3, Worn)];

    // how far a framework raises the wearer unless the shoe is measured flat; with no framework, how high a heel is by its shape
    private static IEnumerable<CoverageRule> Heels(string keyword, (double From, double To) lift, (double From, double To) raised)
    {
        CoverageTerm[] shape = [.. HeelsByShape(lift.From, lift.To), NoFrameworkHeel()];
        CoverageTerm[] framework = [HeelsByFramework(raised.From, raised.To), .. HeelsNotFlat(HighHeel)];
        return
            from sex in new[] { MaleFemaleGender.Female, MaleFemaleGender.Male }
            where Catalogued.Contains(Sexed(keyword, sex))
            from rule in new[]
            {
                new CoverageRule(Sexed(keyword, sex), sex, shape, Reported: framework[..1]),
                new CoverageRule(Sexed(keyword, sex), sex, framework),
            }
            select rule;
    }

    // SAKR's male keywords end in _MALE
    private static string Sexed(string keyword, MaleFemaleGender sex) => sex == MaleFemaleGender.Male ? keyword + "_MALE" : keyword;
}
