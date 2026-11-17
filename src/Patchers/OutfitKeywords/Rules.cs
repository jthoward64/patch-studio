// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Shorthands for writing coverage rules.</summary>
internal static class Rules
{
    /// <summary>Keywords a body piece carries: Advanced Nudity Detection takes one as covering everything unless told otherwise, and the body outfit keywords go on them alone.</summary>
    public static IReadOnlyList<string> BodyPieces { get; } = ["ArmorCuirass", "ClothingBody"];

    public static IReadOnlyList<MaleFemaleGender> Sexes { get; } = [MaleFemaleGender.Female, MaleFemaleGender.Male];

    public static CoverageRule Female(string keyword, CoverageTerm[] terms, IReadOnlyList<string>? requires = null) => new(keyword, MaleFemaleGender.Female, terms, requires);

    public static CoverageRule Male(string keyword, CoverageTerm[] terms, IReadOnlyList<string>? requires = null) => new(keyword, MaleFemaleGender.Male, terms, requires);

    /// <summary>One keyword for either sex.</summary>
    public static IEnumerable<CoverageRule> Both(string keyword, Func<MaleFemaleGender, CoverageTerm[]> terms, IReadOnlyList<string>? requires = null) =>
        Sexes.Select(sex => new CoverageRule(keyword, sex, terms(sex), requires));

    /// <summary>One keyword for either sex, decided by either leg; the other's measurements are given beside it, so a mismatch shows.</summary>
    public static IEnumerable<CoverageRule> EitherLeg(string keyword, Func<MaleFemaleGender, Leg, CoverageTerm[]> terms, IReadOnlyList<string>? requires = null) =>
        from pair in Leg.Both
        from sex in Sexes
        select new CoverageRule(keyword, sex, terms(sex, pair.Measured), requires, terms(sex, pair.Other));
}
