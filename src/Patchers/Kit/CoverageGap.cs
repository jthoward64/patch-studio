// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>How far cloth stands off the skin, in game units: the median over a check's rays that cross the skin and then meet cloth.</summary>
/// <param name="Name">How a reason names it, such as "left thigh".</param>
/// <param name="Check">The check.</param>
/// <remarks>Null when no ray meets cloth beyond the skin, as where nothing is worn or the wearer's body is unknown.</remarks>
public sealed record CoverageGap(string Name, CoverageCheck Check) : CoverageMeasure(Name)
{
    public override IReadOnlyList<CoverageCheck> Checks => [Check];

    public override double? Value(Func<CoverageCheck, CoverageResult> result)
    {
        List<double> gaps = [.. (result(Check).Hits ?? []).Where(h => h.Distance > h.Skin).Select(h => (double)(h.Distance!.Value - h.Skin!.Value)).Order()];
        return gaps.Count == 0 ? null : gaps.Count % 2 == 1 ? gaps[gaps.Count / 2] : (gaps[(gaps.Count / 2) - 1] + gaps[gaps.Count / 2]) / 2;
    }

    public override string Describe(double? value) =>
        $"{Name} {(value is { } v ? v.ToString("F1", CultureInfo.InvariantCulture) + " units" : "unknown")} off the skin";
}
