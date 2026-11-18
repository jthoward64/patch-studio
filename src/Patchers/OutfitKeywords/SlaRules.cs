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
    // the share of the waist a string's side strings cover, and a C-string's absent ones do not
    private const double SideStrings = 0.02;

    // SexLab Aroused rates the body armor, in the body's slot; a modular set's other pieces, in other slots, are not rated
    private static readonly RecordTest BodySlot = new("a body piece in the body slot", r => BodyPieces.Holds(r) && r.Record is Mutagen.Bethesda.Skyrim.IArmorGetter { BodyTemplate: { } t } && t.FirstPersonFlags.HasFlag(Mutagen.Bethesda.Skyrim.BipedObjectFlag.Body));

    // how far a heel lifts the foot to count as one, in game units
    private const double Heeled = 2;

    private static readonly ClothFilter Any = new(ClothOpacity.Any);

    // back from the calf: a long cape hangs well behind it
    private static readonly CoverageCheck BehindCalf = new(new BodyPoint(BodyRegion.LeftCalf, 0.3f), new Aim(180), new Cone(10, 20), MaxDistance: 30);

    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        .. Both("SLA_ArmorPartTop", sex => Front(sex, Any)),
        .. Both("SLA_ArmorPartBottom", sex => [Covered("crotch", Genitals(sex), 0.8, Any), Covered("rear", Rear, 0.8, Any)]),
        .. Both("SLA_HasSleeves", _ => [Covered("left upper arm", LeftUpperArm, 0.45, Any), Covered("right upper arm", RightUpperArm, 0.45, Any)]),
        .. Both("SLA_Brabikini", _ => Bra(0.3, 1, Any)),
        .. Both("SLA_PastiesNipple", _ => [Within(new CoverageShare("breasts", BreastSkin, Any), 0.02, 0.22), Open("body", Body, 0.05, Any)]),
        .. EitherLeg("SLA_PantsNormal", (sex, leg) => [.. Pants(sex, leg, Any), Within(leg.Hem(Any), 0.85, 1)]),
        .. EitherLeg("SLA_MicroHotpants", (sex, leg) => [.. Pants(sex, leg, Any), Within(leg.Hem(Any), 0, 0.1)]),
        .. EitherLeg("SLA_FullSkirt", (_, leg) => [.. Skirt(leg, Any), Within(leg.Hem(Any), 0.75, 1)]),
        .. EitherLeg("SLA_MiniSkirt", (_, leg) => [.. Skirt(leg, Any), Within(leg.Hem(Any), 0.15, 0.4)]),
        .. EitherLeg("SLA_MicroSkirt", (_, leg) => [.. Skirt(leg, Any), Within(leg.Hem(Any), 0, 0.15)]),
        .. Both("SLA_ShowgirlSkirt", sex => [Covered("pelvis back", PelvisBackSkin, 0.8, Any), Open("genitals", Genitals(sex), 0.25, Any)]),
        .. Both("SLA_PelvicCurtain", sex => [Covered("genitals", Genitals(sex), 0.6, Any), OffSkin("genitals", Genitals(sex), 1.5, double.PositiveInfinity), Open("between thighs", BetweenThighs, 0.3, Any)]),
        .. EitherLeg("SLA_PantiesNormal", (sex, leg) => [.. Panty(sex, leg, Any), FullBack(Any)]),
        .. Thong(Any).SelectMany(back => EitherLeg("SLA_ThongT", (sex, leg) => [.. Panty(sex, leg, Any), .. back])),
        // full behind, cut high at the sides
        .. EitherLeg("SLA_ThongLowleg", (sex, leg) => [.. Panty(sex, leg, Any), FullBack(Any), Open("left hip", LeftHip, 0.2, Any), Open("right hip", RightHip, 0.2, Any)]),
        // a string behind and at the hips, or none at all
        .. EitherLeg("SLA_ThongGstring", (sex, leg) => [.. Panty(sex, leg, Any), .. StringBack(Any), Covered("waist", WaistRing, SideStrings, Any)]),
        .. EitherLeg("SLA_ThongCString", (sex, leg) => [.. Panty(sex, leg, Any), .. StringBack(Any), Under("waist", WaistRing, SideStrings, Any)]),
        .. Both("SLA_PastiesCrotch", sex => [Covered("genitals", Genitals(sex), 0.6, Any), Open("between thighs", BetweenThighs, 0.1, Any), Open("rear", RearDense, 0.05, Any), Open("body", Body, 0.03, Any)]),
        // opaque and close round the lower leg, or see-through as stockings are
        // nothing under the foot, as a boot has
        .. EitherLeg("SLA_HasLeggings", (_, leg) => [Covered($"{leg.Name} calf", leg.AroundCalf(0.5f), 0.6), OffSkin($"{leg.Name} calf", leg.AroundCalf(0.5f), 0, 1), Covered($"{leg.Name} low thigh", leg.AroundThigh(0.9f), 0.6), Open("under the left foot", LeftUnderFoot[2], 0.2, UnderFootCloth), Open("under the right foot", RightUnderFoot[2], 0.2, UnderFootCloth)]),
        .. EitherLeg("SLA_HasStockings", (_, leg) => Stockings(leg)),
        // by the shoe's shape and by what a heels framework records, each given beside the other so a mismatch shows
        // heeled boots, which cover the ankle, and heeled shoes, which do not; any heel, by shape or by a heels framework
        Female("SLA_BootsHeels", [.. HeelsByShape(Heeled, double.PositiveInfinity), Covered("ankle", Leg.Left.AroundCalf(0.9f), 0.5, Any)]) with { Reported = [HeelsByFramework(Heeled, double.PositiveInfinity)] },
        Female("SLA_BootsHeels", [HeelsByFramework(Heeled, double.PositiveInfinity), Covered("ankle", Leg.Left.AroundCalf(0.9f), 0.5, Any)]) with { Reported = HeelsByShape(Heeled, double.PositiveInfinity) },
        Female("SLA_KillerHeels", [.. HeelsByShape(Heeled, double.PositiveInfinity), Under("ankle", Leg.Left.AroundCalf(0.9f), 0.5, Any)]) with { Reported = [HeelsByFramework(Heeled, double.PositiveInfinity)] },
        Female("SLA_KillerHeels", [HeelsByFramework(Heeled, double.PositiveInfinity), Under("ankle", Leg.Left.AroundCalf(0.9f), 0.5, Any)]) with { Reported = HeelsByShape(Heeled, double.PositiveInfinity) },
        // capes hang off the back, past the calves or only to the waist
        .. Both("SLA_ArmorCapeFull", _ => [Covered("back", ChestBack, 0.6, Any), OffSkin("back", ChestBack, 1, double.PositiveInfinity), Covered("behind the calf", BehindCalf, 0.6, Any)]),
        .. Both("SLA_ArmorCapeMini", _ => [Covered("back", ChestBack, 0.6, Any), OffSkin("back", ChestBack, 1, double.PositiveInfinity), Open("behind the calf", BehindCalf, 0.2, Any)]),
        // body outfits, one to a piece: how much of the body, how tight, how see-through
        // as SexLab Aroused names them: Sexy, form-fitting but not revealing; Naked, showing too much to be clothed; Slooty,
        // revealing without a bikini's cut
        .. Both("SLA_ArmorPretty", _ => [Within(Torso(), 0.65, 1)], BodySlot),
        .. Both("EroticArmor", sex => [BreastsBare(sex, 0.2)], BodySlot),
        .. Both("EroticArmor", sex => [Open("genitals", Genitals(sex), 0.2)], BodySlot),
        .. Both("SLA_ArmorHalfNaked", _ => [Within(Torso(), 0.15, 0.45), Covered("belly", BellySkin, 0.15)], BodySlot),
        .. Both("SLA_ArmorHalfNakedBikini", sex => [.. Front(sex, Any), Covered("genitals", Genitals(sex), 0.6, Any), Open("belly", BellyFront, 0.25, Any), Open("body", Body, 0.25, Any)], BodyPieces),
        // one piece over the torso and crotch, the legs bare
        .. Both("SLA_ArmorLewdLeotard", sex => [.. Front(sex, Any), Covered("belly", BellyFront, 0.6, Any), Covered("genitals", Genitals(sex), 0.6, Any), Within(Leg.Left.Hem(Any), 0, 0.1), Open("body", Body, 0.6, Any)], BodyPieces),
        .. Both("SLA_ArmorSpendex", _ => [Covered("body", Body, 0.6, Any), OffSkin("body", Body, 0, 0.6)], BodyPieces),
        .. Both("SLA_ArmorTransparent", _ => [Covered("body", Body, 0.3, Any), SeeThrough("body", Body, 0.3, 1)], BodyPieces),
        .. Both("SLA_ArmorCurtain", sex => [Covered("genitals", Genitals(sex), 0.6, Any), OffSkin("genitals", Genitals(sex), 1.5, double.PositiveInfinity), Open("between thighs", BetweenThighs, 0.3, Any)], BodyPieces),
    ];
}
