// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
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

    // cloth this close to the skin all round is worn tight; over the breasts even a tight top stands a little off
    private const double Tight = 0.6;
    private const double TightOverBreasts = 1;

    // see-through enough to read as sheer
    private const double Sheer = 0.3;

    // the buttocks' skin this covered is all of it, the bottom not showing
    private const double ButtocksCovered = 0.8;

    // the armor layer, by the record: the game's armor keyword, or a piece in armor slots that leaves the body's to clothes
    private static readonly RecordTest[] ArmorRecords = [RecordTest.AnyKeyword("ObjectTypeArmor"), new("in armor slots, not the body's", InArmorSlots)];

    private const BipedObjectFlag ArmorSlots = BipedObjectFlag.TorsoArmor | BipedObjectFlag.LeftArmArmor | BipedObjectFlag.RightArmArmor | BipedObjectFlag.LeftLegArmor | BipedObjectFlag.RightLegArmor;

    // or by its shape: outerwear, standing well off the chest, as jackets, vests and plate carriers do and fitted clothes do not
    private static readonly CoverageTerm[] Outerwear = [Covered("chest", ChestSkin, 0.3, Worn), OffSkin("chest", ChestSkin, 1, double.PositiveInfinity)];

    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        // sleeveless, or a tube top
        .. Both("sakr_kwd_topTagTankTop", sex => [.. Front(sex), Open("left upper arm", LeftUpperArm, 0.2), Open("right upper arm", RightUpperArm, 0.2)]),
        .. Both("sakr_kwd_topTagHalterTop", sex => [.. Front(sex), Open("back", BackCross, 0.3), Open("left shoulder top", LeftShoulderTop, 0.2), Open("right shoulder top", RightShoulderTop, 0.2)]),
        .. Both("sakr_kwd_topTagCropTop", sex => [.. Front(sex), Open("belly", BellyFront, 0.3)]),
        // open at the sides, or so short beneath that the breasts' undersides show
        Female("sakr_kwd_topTagSideBoob", [.. Front(MaleFemaleGender.Female), Open("left side", ChestLeftSide, 0.3), Open("right side", ChestRightSide, 0.3)]),
        Female("sakr_kwd_topTagSideBoob", [.. Front(MaleFemaleGender.Female, Worn), Open("under the breasts", BreastUnderSkin, 0.3, Worn)]),
        .. Both("sakr_kwd_topTagTight", sex => [.. Front(sex), Covered("chest back", ChestBack, 0.8), .. sex == MaleFemaleGender.Female ? [OffSkin("breasts", BreastSkin, 0, TightOverBreasts)] : new[] { OffSkin("chest front", ChestFront, 0, Tight), OffSkin("chest back", ChestBack, 0, Tight) }]),
        .. Both("sakr_kwd_topTagSheer", sex => [.. Front(sex, Worn), SeeThrough("chest", sex == MaleFemaleGender.Female ? BreastSkin : ChestFront, Sheer, 1)]),
        // how far down the breastbone the neckline stays open: none, between the breasts, or past the nipples
        // between the steps of 0.15 it is measured in
        Female("sakr_kwd_topFull", [.. Front(MaleFemaleGender.Female), Within(Cleavage, 0, 0.375)]),
        Female("sakr_kwd_topCleavage", [.. Front(MaleFemaleGender.Female), Within(Cleavage, 0.375, 0.825)]),
        Female("sakr_kwd_topLowCutCleavage", [.. Front(MaleFemaleGender.Female), Within(Cleavage, 0.825, 1)]),
        Male("sakr_kwd_topFull_MALE", [Covered("chest front", ChestFront, 0.8), Covered("chest back", ChestBack, 0.8), Covered("belly", BellyFront, 0.8)]),
        Male("sakr_kwd_topBreast_MALE", [Covered("chest front", ChestFront, 0.8), Open("belly", BellyFront, 0.3)]),
        Male("sakr_kwd_topSmallCoverage_MALE", [Covered("chest front", ChestFront, 0.1), Open("chest front", ChestFront, 0.5)]),
        Male("sakr_kwd_topTagFrontTorso_MALE", [Covered("chest front", ChestFront, 0.8), Open("chest back", ChestBack, 0.2)]),
        // armor pieces: most of the upper body, the breasts only, or barely the nipples
        .. ArmorTop("sakr_kwd_armorTopFull", sex => [.. Front(sex), Covered("chest back", ChestBack, 0.8), Covered("belly", BellyFront, 0.6)]),
        .. ArmorTop("sakr_kwd_armorTopBreast", sex => [.. Front(sex), Open("belly", BellyFront, 0.3)]),
        .. ArmorTop("sakr_kwd_armorTopLewd", sex => sex == MaleFemaleGender.Female ? [Within(new CoverageShare("breasts", BreastSkin, Worn), 0.05, 0.4)] : [Covered("chest front", ChestFront, 0.05), Open("chest front", ChestFront, 0.4)]),
        // most of the legs, the butt and groin only, or barely the groin
        .. ArmorBottom("sakr_kwd_armorBottomFull", (_, leg) => [Within(leg.Hem(Worn), 0.5, 1)]),
        .. ArmorBottom("sakr_kwd_armorBottomButt", (sex, leg) => [Covered("crotch", Genitals(sex), 0.6), Covered("rear", Rear, 0.8), Within(leg.Hem(Worn), 0, 0.3)]),
        .. ArmorBottom("sakr_kwd_armorBottomLewd", (sex, leg) => [Covered("crotch", Genitals(sex), 0.3), Open("buttocks", ButtSkin, 0.35, Worn), Within(leg.Hem(Worn), 0, 0.15)]),
        // as SAKR describes them: long to the knee or below; shorts bare much of the thigh but cover the buttocks; hot pants
        // so short the bottom of the buttocks shows; the hem in steps of 0.1 from 0.05, the knee at 0.5
        .. EitherLeg("sakr_kwd_pantsLong", (sex, leg) => [.. Pants(sex, leg, Worn), Within(leg.Hem(Worn), 0.45, 1)]),
        .. EitherLeg("sakr_kwd_pantsShorts", (sex, leg) => [.. Pants(sex, leg, Worn), Within(leg.Hem(Worn), 0, 0.35), Covered("buttocks", ButtSkin, ButtocksCovered, Worn)]),
        .. EitherLeg("sakr_kwd_pantsHotPants", (sex, leg) => [.. Pants(sex, leg, Worn), Within(leg.Hem(Worn), 0, 0.15), Within(new CoverageShare("buttocks", ButtSkin, Worn), 0.2, ButtocksCovered)]),
        // cover in front and none behind
        .. EitherLeg("sakr_kwd_pantsThong", (sex, leg) => [Covered("crotch", Genitals(sex), 0.8, Worn), Open("rear", Rear, 0.3, Worn), Within(leg.Hem(Worn), 0, 0.15)]),
        .. EitherLeg("sakr_kwd_pantsTagTight", (sex, leg) => [.. Pants(sex, leg, Worn), Within(leg.Hem(Worn), 0.25, 1), OffSkin($"{leg.Name} mid thigh", leg.AroundThigh(0.5f), 0, Tight)]),
        .. EitherLeg("sakr_kwd_pantsTagSheer", (sex, leg) => [.. Pants(sex, leg, Worn), Within(leg.Hem(Worn), 0.25, 1), SeeThrough($"{leg.Name} mid thigh", leg.AroundThigh(0.5f), Sheer, 1)]),
        // long to the knee or below; short well below the buttocks; mini barely covering them; micro showing their bottom
        .. EitherLeg("sakr_kwd_skirtLong", (_, leg) => [.. Skirt(leg), Within(leg.Hem(), 0.45, 1)]),
        .. EitherLeg("sakr_kwd_skirtShort", (_, leg) => [.. Skirt(leg), Within(leg.Hem(), 0.15, 0.35)]),
        .. EitherLeg("sakr_kwd_skirtMini", (_, leg) => [.. Skirt(leg), Within(leg.Hem(), 0, 0.05), Covered("buttocks", ButtSkin, ButtocksCovered, Worn)]),
        .. EitherLeg("sakr_kwd_skirtMicro", (_, leg) => [.. Skirt(leg), Within(leg.Hem(), 0, 0.05), Open("buttocks", ButtSkin, ButtocksCovered, Worn)]),
        .. EitherLeg("sakr_kwd_skirtTagTight", (_, leg) => [.. Skirt(leg), Within(leg.Hem(), 0.15, 1), OffSkin($"{leg.Name} high thigh", leg.AroundThigh(0.1f), 0, Tight)]),
        .. EitherLeg("sakr_kwd_skirtTagSheer", (_, leg) => [.. Skirt(leg, Worn), Within(leg.Hem(Worn), 0.15, 1), SeeThrough($"{leg.Name} high thigh", leg.AroundThigh(0.1f), Sheer, 1)]),
        // how much of the breasts' skin is covered, and not the belly as a top would
        Female("sakr_kwd_braNormal", [.. Bra(0.6, 1, Worn)]),
        Female("sakr_kwd_braBikini", [.. Bra(0.25, 0.6, Worn)]),
        Female("sakr_kwd_braMicroBikini", [.. Bra(0.02, 0.25, Worn)]),
        Female("sakr_kwd_braTagSheer", [.. Bra(0.05, 1, Worn), SeeThrough("breasts", BreastSkin, Sheer, 1)]),
        // the crotch covered and not the thighs or belly; then how much of the buttocks, or of a strip across them
        .. EitherLeg("sakr_kwd_pantyNormal", (sex, leg) => [.. Panty(sex, leg, Worn), FullBack(Worn)]),
        .. EitherLeg("sakr_kwd_pantyThong", (sex, leg) => [.. Panty(sex, leg, Worn), .. ThongBack(Worn)]),
        .. EitherLeg("sakr_kwd_pantyGString", (sex, leg) => [.. Panty(sex, leg, Worn), .. StringBack(Worn)]),
        .. EitherLeg("sakr_kwd_pantyTagSheer", (sex, leg) => [.. Panty(sex, leg, Worn), SeeThrough("crotch", Genitals(sex), Sheer, 1)]),
        // knee-high, boots included as SAKR's own example has it, with nothing between the thighs as pantyhose, which are pants, have
        .. EitherLeg("sakr_kwd_stockingsLong", (_, leg) => KneeHigh(leg)),
        .. EitherLeg("sakr_kwd_stockingsTagSheer", (_, leg) => [.. KneeHigh(leg), SeeThrough($"{leg.Name} calf", leg.AroundCalf(0.5f), Sheer, 1)]),
        // by the shoe's shape and by what a heels framework records, each given beside the other so a mismatch shows
        .. Heels("sakr_kwd_shoesHighHeels", (2, 7.9), (2, 7.9)),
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

    private static IEnumerable<CoverageRule> Both(string keyword, Func<MaleFemaleGender, CoverageTerm[]> terms, RecordTest? requires = null) =>
        from sex in new[] { MaleFemaleGender.Female, MaleFemaleGender.Male }
        where Catalogued.Contains(Sexed(keyword, sex))
        select new CoverageRule(Sexed(keyword, sex), sex, terms(sex), requires);

    private static IEnumerable<CoverageRule> ArmorTop(string keyword, Func<MaleFemaleGender, CoverageTerm[]> terms) =>
        [.. ArmorRecords.SelectMany(test => Both(keyword, terms, test)), .. Both(keyword, sex => [.. terms(sex), .. Outerwear])];

    private static IEnumerable<CoverageRule> ArmorBottom(string keyword, Func<MaleFemaleGender, Leg, CoverageTerm[]> terms) =>
        ArmorRecords.SelectMany(test => EitherLeg(keyword, terms, test));

    private static bool InArmorSlots(IRecordContext record) =>
        record.Record is IArmorGetter { BipedBodyTemplate.FirstPersonFlags: var slots } && (slots & ArmorSlots) != 0 && !slots.HasFlag(BipedObjectFlag.Body);

    private static CoverageTerm[] KneeHigh(Leg leg) =>
        [Covered($"{leg.Name} calf", leg.AroundCalf(0.5f), 0.6, Stocking), Open("between thighs", BetweenThighs, 0.3, Worn)];

    // how high a heel is by its shape, and how far a framework raises the wearer
    private static IEnumerable<CoverageRule> Heels(string keyword, (double From, double To) lift, (double From, double To) raised)
    {
        var shape = HeelsByShape(lift.From, lift.To);
        var framework = HeelsByFramework(raised.From, raised.To);
        return
            from sex in new[] { MaleFemaleGender.Female, MaleFemaleGender.Male }
            where Catalogued.Contains(Sexed(keyword, sex))
            from rule in new[]
            {
                new CoverageRule(Sexed(keyword, sex), sex, shape, Reported: [framework]),
                new CoverageRule(Sexed(keyword, sex), sex, [framework], Reported: shape),
            }
            select rule;
    }

    // SAKR's male keywords end in _MALE
    private static string Sexed(string keyword, MaleFemaleGender sex) => sex == MaleFemaleGender.Male ? keyword + "_MALE" : keyword;
}
