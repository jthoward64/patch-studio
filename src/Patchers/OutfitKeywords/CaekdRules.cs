// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using static PatchStudio.Patchers.Kit.BodyChecks;
using static PatchStudio.Patchers.Kit.Garments;
using static PatchStudio.Patchers.OutfitKeywords.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>CAEKD's keywords: whether nipples, navel, genitals and waist are covered, its men's ending in M, and whether an item is underwear.</summary>
internal static class CaekdRules
{
    public static IReadOnlyList<CoverageRule> All { get; } =
    [
        .. Pair("CoveredNipples", "ExposedNipples", 0.6, 0.25, _ => [("left nipple", LeftNipple), ("right nipple", RightNipple)]),
        .. Pair("CoveredNavel", "ExposedNavel", 0.6, 0.25, _ => [("navel", Navel)]),
        .. Pair("CoveredGenitals", "ExposedGenitals", 0.6, 0.25, sex => [("genitals", Genitals(sex))]),
        .. Pair("CoveredWaist", "ExposedWaist", 0.85, 0.3, _ => [("waist", Waist)]),
        // a bra or a panty
        .. Both("ClothingUnderwear", _ => Bra(0.3, 1)),
        .. EitherLeg("ClothingUnderwear", (sex, leg) => Panty(sex, leg)),
    ];

    private static IEnumerable<CoverageRule> Pair(string covered, string exposed, double atLeast, double atMost, Func<MaleFemaleGender, (string Name, Contract.Coverage.CoverageCheck Check)[]> checks) =>
        from sex in Sexes
        let suffix = sex == MaleFemaleGender.Male ? "M" : ""
        from rule in new[]
        {
            new CoverageRule(covered + suffix, sex, [.. checks(sex).Select(c => Terms.Covered(c.Name, c.Check, atLeast))]),
            new CoverageRule(exposed + suffix, sex, [.. checks(sex).Select(c => Terms.Open(c.Name, c.Check, atMost))]),
        }
        select rule;
}
