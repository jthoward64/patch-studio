// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>The share of a check's rays that met opaque cloth, or any cloth.</summary>
/// <param name="Name">How a reason names it, such as "chest front".</param>
/// <param name="Check">The check.</param>
/// <param name="SeeThrough">Whether see-through cloth counts: what a garment's shape is, rather than what it hides.</param>
public sealed record CoverageShare(string Name, CoverageCheck Check, bool SeeThrough = false) : CoverageMeasure(Name)
{
    public override IReadOnlyList<CoverageCheck> Checks => [Check];

    public override double? Value(Func<CoverageCheck, CoverageResult> result) => Blocked(result(Check), SeeThrough);

    public override string Describe(double? value) => $"{Name} {(value is { } v ? Percent(v) : "unknown")} covered";

    /// <summary>The share of a result's rays that met a surface; null when the skeleton lacks the region's bones.</summary>
    /// <param name="result">The check's result.</param>
    /// <param name="seeThrough">Whether see-through surfaces count.</param>
    public static double? Blocked(CoverageResult result, bool seeThrough) =>
        result.Hits is { Count: > 0 } hits ? hits.Count(h => h.Blocked && (seeThrough || h.Alpha is not { Opaque: false })) / (double)hits.Count : null;
}
