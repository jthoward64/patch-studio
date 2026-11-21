// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;
using PatchStudio.Patchers.Kit;
using static PatchStudio.Patchers.Kit.BodyChecks;
using static PatchStudio.Patchers.Kit.Garments;
using static PatchStudio.Patchers.Kit.Terms;
using static PatchStudio.Patchers.OutfitKeywords.Rules;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>SexLab Aroused and OSL Aroused's keywords: the kind of garment, and for body outfits, the kind of outfit.</summary>
/// <remarks>These name a garment's shape, so see-through cloth counts except where the keyword is about what shows.</remarks>
internal static class SlaRules
{
    // how much a skin-tight piece covers of what it is worn on, and the most it stands off the skin, in game units
    private const double SkinTightCovered = 0.8;
    private const double SkinTight = 0.25;

    // how far a heel lifts the foot to count as one, in game units
    private const double Heeled = 2;

    // the most see-through cloth still drawn
    private const double Sheerest = 0.9;

    private static readonly ClothFilter Any = new(ClothOpacity.Any);

    // back from the calf: a long cape hangs well behind it
    private static readonly CoverageCheck BehindCalf = new(new BodyPoint(BodyRegion.LeftCalf, 0.3f), new Aim(180), new Cone(10, 20), MaxDistance: 30);

    // forward and down under the crotch from low on the pelvis
    private static readonly CoverageCheck UnderTheCrotchFront = new(new BodyPoint(BodyRegion.Pelvis, 0.3f), new Aim(0, -56), new Cone(20, 36));

    private static readonly CoverageTerm[] Cape = [Covered(Regions.Back, ChestBack, 0.6, Any), OffSkin(Regions.Back, ChestBack, 1, double.PositiveInfinity), Open(Regions.BellyFront, BellyFront, 0.3, Any), Covered(Regions.Shoulders, Shoulders, 0.4, Any)];

    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        .. Both("SLA_ArmorPartTop", sex => Front(sex, Any)),
        // a piece over the crotch, from the front and below; a thong's bare rear still makes one
        .. Both("SLA_ArmorPartBottom", sex => [Covered(Regions.Crotch, Genitals(sex), 0.8, Any), Covered(Regions.CrotchFront, UnderTheCrotchFront, 0.75, Any)]),
        .. Both("SLA_HasSleeves", _ => [Covered(Regions.LeftUpperArm, LeftUpperArm, 0.45, Any), Covered(Regions.RightUpperArm, RightUpperArm, 0.45, Any)]),
        .. Held(Any).SelectMany(held => Both("SLA_Brabikini", _ => [.. Bra(0.3, 1, Any), held])),
        .. Both("SLA_PastiesNipple", _ => Pasties(ClothFilter.Visible)),
        .. EitherLeg("SLA_PantsNormal", (sex, leg) => [.. Pants(sex, leg, Any), Within(leg.Hem(Any), 0.85, 1)]),
        .. EitherLeg("SLA_MicroHotpants", (sex, leg) => [.. Pants(sex, leg, Any), Within(leg.Hem(Any), 0, 0.1)]),
        .. Skirts.Lengths([new("SLA_MicroSkirt", 0, 0.05), new("SLA_MiniSkirt", 0.1, 0.4), new("SLA_FullSkirt", 0.75, 1)], Any)
            .SelectMany(length => LegPair(length.Keyword, length.Terms)),
        .. Both("SLA_ShowgirlSkirt", sex => [Covered(Regions.PelvisBack, Seat, 0.8, Any), Open(Regions.PelvisFront, PelvisFront, 0.7, Any), Open(Regions.Genitals, Genitals(sex), 0.25, Any), Open(Regions.UpperBackHanging, ChestBack, 0.5, HangingCloth)]),
        .. Both("SLA_PelvicCurtain", sex => [.. Hangs(Regions.Genitals, Genitals(sex)), Open(Regions.BetweenThighs, BetweenThighs, 0.3, Any)]),
        .. EitherLeg("SLA_PantiesNormal", (sex, leg) => [.. Panty(sex, leg, Any), FullBack(Any)]),
        .. Thong(Any).SelectMany(back => EitherLeg("SLA_ThongT", (sex, leg) => [.. Panty(sex, leg, Any), .. back])),
        // a string behind and at the hips, or none at all
        .. EitherLeg("SLA_ThongGstring", (sex, leg) => [.. Panty(sex, leg, Any), .. GStringBack(Any)]),
        .. EitherLeg("SLA_ThongCString", (sex, leg) => [.. Panty(sex, leg, Any), .. CStringBack(Any)]),
        .. Both("SLA_PastiesCrotch", sex => [Covered(Regions.Genitals, Genitals(sex), 0.6, ClothFilter.Visible), Open(Regions.BetweenThighs, BetweenThighs, 0.1, ClothFilter.Visible), Open(Regions.Cleft, ButtCleft, 0.05, ClothFilter.Visible), Open(Regions.Body, Body, 0.03, ClothFilter.Visible)]),
        // opaque and close round the lower leg, or see-through as stockings are
        // nothing under the foot, as a boot has
        .. EitherLeg("SLA_HasLeggings", (_, leg) => [Covered(Regions.Calf(leg), leg.AroundCalf(0.5f), 0.6), OffSkin(Regions.Calf(leg), leg.AroundCalf(0.5f), 0, 1), Covered(Regions.LowThigh(leg), leg.AroundThigh(0.9f), 0.6), Open(Regions.UnderTheLeftFoot, LeftUnderFoot[2], 0.2, UnderFootCloth), Open(Regions.UnderTheRightFoot, RightUnderFoot[2], 0.2, UnderFootCloth)]),
        .. EitherLeg("SLA_HasStockings", (_, leg) => Stockings(leg)),
        // heeled boots, which cover the ankle, and heeled shoes, which do not
        .. ShoeHeels.Between(Heeled, double.PositiveInfinity, Heeled).Select(heel => Female("SLA_BootsHeels", [.. heel.Terms, Covered(Regions.Ankle, Leg.Left.AroundCalf(0.9f), 0.5, Any)]) with { Reported = heel.Reported }),
        .. ShoeHeels.Between(Heeled, double.PositiveInfinity, Heeled).Select(heel => Female("SLA_KillerHeels", [.. heel.Terms, Under(Regions.Ankle, Leg.Left.AroundCalf(0.9f), 0.5, Any)]) with { Reported = heel.Reported }),
        // capes hang off the back, past the calves or only to the waist
        // a cape hangs down the back and leaves the front open, as a robe does not
        .. Both("SLA_ArmorCapeFull", _ => [.. Cape, Covered(Regions.BehindTheCalf, BehindCalf, 0.6, Any)]),
        .. Both("SLA_ArmorCapeMini", _ => [.. Cape, Open(Regions.BehindTheCalf, BehindCalf, 0.2, Any)]),
        // body outfits, one to a piece: how much of the body, how tight, how see-through
        // as SexLab Aroused names them: Sexy, form-fitting but not revealing; Naked, showing too much to be clothed; Slooty,
        // revealing without a bikini's cut
        .. Both("EroticArmor", sex => [BreastsBare(sex, 0.2)], BodySlot),
        .. Both("EroticArmor", sex => [Open(Regions.Genitals, Genitals(sex), 0.2)], BodySlot),
        .. Both("SLA_ArmorHalfNaked", _ => [Within(Torso(), 0.15, 0.45), Covered(Regions.Belly, Belly, 0.15)], BodySlot),
        .. Both("SLA_ArmorHalfNakedBikini", sex => [.. Front(sex, Any), Covered(Regions.Genitals, Genitals(sex), 0.6, Any), Open(Regions.Belly, BellyFront, 0.25, Any), Open(Regions.Body, Body, 0.25, Any)], BodyPieces),
        // one piece over the torso and crotch, the legs bare
        .. Both("SLA_ArmorLewdLeotard", sex => [.. Front(sex, Any), Covered(Regions.Belly, BellyFront, 0.6, Any), Covered(Regions.Genitals, Genitals(sex), 0.6, Any), Within(Leg.Left.Hem(Any), 0, 0.1), Open(Regions.Body, Body, 0.6, Any)], BodyPieces),
        // skin-tight: nearly all the body, or both legs whole, in cloth lying on the skin; stockings are their own
        .. Both("SLA_ArmorSpendex", _ => [Covered(Regions.Body, Body, SkinTightCovered, Any), OffSkin(Regions.Body, Body, 0, SkinTight)], BodyPieces),
        .. Both("SLA_ArmorSpendex", _ => [.. new[] { Leg.Left, Leg.Right }.SelectMany(leg => (CoverageTerm[])[Covered(Regions.LowThigh(leg), leg.AroundThigh(0.5f), SkinTightCovered, Any), OffSkin(Regions.LowThigh(leg), leg.AroundThigh(0.5f), 0, SkinTight), Covered(Regions.Calf(leg), leg.AroundCalf(0.5f), SkinTightCovered, Any), OffSkin(Regions.Calf(leg), leg.AroundCalf(0.5f), 0, SkinTight)])]).Select(r => r with { Outranked = ["SLA_HasStockings"] }),
        .. Both("SLA_ArmorTransparent", _ => [Covered(Regions.Body, Body, 0.3, Any), SeeThrough(Regions.Body, Body, 0.3, 1)], BodyPieces),
        // or a sheer top or bottom, however little else it covers; cloth all cut away is not there to see through
        .. Both("SLA_ArmorTransparent", sex => [.. Front(sex, Any), BreastsSeeThrough(sex, 0.2, Sheerest)], BodyPieces),
        .. Both("SLA_ArmorTransparent", sex => [Covered(Regions.Genitals, Genitals(sex), 0.6, Any), SeeThrough(Regions.Genitals, Genitals(sex), 0.2, Sheerest)], BodyPieces),
        .. Both("SLA_ArmorCurtain", sex => [.. Hangs(Regions.Genitals, Genitals(sex)), Open(Regions.BetweenThighs, BetweenThighs, 0.3, Any)], BodyPieces),
    ];
}
