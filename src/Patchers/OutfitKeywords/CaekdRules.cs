// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.MeshShape;
using static PatchStudio.Patchers.Kit.BodyChecks;
using static PatchStudio.Patchers.Kit.Garments;
using static PatchStudio.Patchers.OutfitKeywords.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>CAEKD's keywords: whether nipples, navel, genitals and waist are covered, its men's ending in M, and whether an item is underwear.</summary>
/// <remarks>
/// PASH reads them: an area shows when any worn item has its Exposed keyword, so Exposed goes only on body pieces and on the
/// pieces of a modular outfit, ones covering another area; an accessory carrying it would bare that area under clothes.
/// </remarks>
internal static class CaekdRules
{
    // each area: its keywords, the share covered that covers it, the share that leaves it exposed, and where it is
    private static readonly (string Covered, string Exposed, double AtLeast, double AtMost, Func<MaleFemaleGender, (string Name, MeshShapeCheck Check)[]> Checks)[] Areas =
    [
        ("CoveredNipples", "ExposedNipples", 0.6, 0.25, _ => [(Regions.LeftNipple, LeftNipple), (Regions.RightNipple, RightNipple)]),
        ("CoveredNavel", "ExposedNavel", 0.6, 0.25, _ => [(Regions.Navel, Navel)]),
        ("CoveredGenitals", "ExposedGenitals", 0.6, 0.25, sex => [(Regions.Genitals, Genitals(sex))]),
        ("CoveredWaist", "ExposedWaist", 0.85, 0.3, _ => [(Regions.Waist, Waist)]),
    ];

    public static IReadOnlyList<MeshShapeRule> All { get; } =
    [
        .. Areas.SelectMany(area => Pair(area.Covered, area.Exposed, area.AtLeast, area.AtMost, area.Checks)),
        // a bra or a panty
        .. Both("ClothingUnderwear", _ => Bra(0.3, 1)),
        .. EitherLeg("ClothingUnderwear", (sex, leg) => Panty(sex, leg)),
    ];

    private static IEnumerable<MeshShapeRule> Pair(string covered, string exposed, double atLeast, double atMost, Func<MaleFemaleGender, (string Name, MeshShapeCheck Check)[]> checks) =>
        from sex in Sexes
        let suffix = sex == MaleFemaleGender.Male ? "M" : ""
        let open = checks(sex).Select(c => Terms.Open(c.Name, c.Check, atMost)).ToArray()
        from rule in new[]
            {
                new MeshShapeRule(covered + suffix, sex, [.. checks(sex).Select(c => Terms.Covered(c.Name, c.Check, atLeast))]),
                new MeshShapeRule(exposed + suffix, sex, open, BodySlot),
            }
            .Concat(Areas.Where(other => other.Exposed != exposed).Select(other => new MeshShapeRule(exposed + suffix, sex, [.. open, .. other.Checks(sex).Select(c => Terms.Covered(c.Name, c.Check, other.AtLeast))])))
        select rule;
}
