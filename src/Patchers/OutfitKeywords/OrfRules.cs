// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Patchers.Kit;
using static PatchStudio.Patchers.Kit.BodyChecks;
using static PatchStudio.Patchers.Kit.Garments;
using static PatchStudio.Patchers.Kit.Terms;
using static PatchStudio.Patchers.OutfitKeywords.Rules;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Outfit Recognition Framework's shape keywords; its colours, materials and tastes are not geometry.</summary>
internal static class OrfRules
{
    private static readonly ClothFilter Any = new(ClothOpacity.Any);

    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        // a top and a skirt in one piece
        .. Skirts.Shapes(Any).SelectMany(skirt => EitherLeg("ORF_Dress", (sex, leg) => [.. Front(sex, Any), .. skirt.Terms(leg), Within(skirt.Hem(leg), 0.4, 1)])),
        // long, loose and sleeved
        .. EitherLeg("ORF_Robes", (_, leg) => [Within(leg.Hem(Any), 0.85, 1), OffSkin(Regions.Calf(leg), leg.AroundCalf(0.5f), 1.5, double.PositiveInfinity), Covered(Regions.LeftUpperArm, LeftUpperArm, 0.6, Any), Covered(Regions.RightUpperArm, RightUpperArm, 0.6, Any)]),
        .. Both("ORF_Hooded", _ => [Covered(Regions.OverTheHead, OverHead, 0.5, Any)], BodyPieces),
        .. Both("ORF_Bra", _ => Bra(0.3, 1)),
        .. EitherLeg("ORF_Underwear", (sex, leg) => Panty(sex, leg)),
        .. Both("ORF_Tight", _ => [Covered(Regions.Body, Body, 0.4, Any), OffSkin(Regions.Body, Body, 0, 0.5)]),
        .. Both("ORF_Transparent", _ => [Covered(Regions.Body, Body, 0.2, Any), SeeThrough(Regions.Body, Body, 0.3, 1)]),
        Female("ORF_Cleavage", [.. Front(MaleFemaleGender.Female, Any), Within(Cleavage, 0.25, 1)]),
        .. Skirts.Lengths([new("ORF_ShortSkirt", 0, 0.35)], Any).SelectMany(length => LegPair(length.Keyword, length.Terms)),
        .. Both("ORF_Revealing", _ => [Within(new CoverageShare(Regions.Body, Body, ClothFilter.Visible), 0.15, 0.5)], BodyPieces),
        .. Both("ORF_NearlyNaked", _ => [Within(new CoverageShare(Regions.Body, Body, ClothFilter.Visible), 0.01, 0.15)], BodyPieces),
    ];
}
