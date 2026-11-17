// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>How much shows through the cloth a check's rays meet, from 0 to 1: their mean <see cref="HitAlpha.Transparency"/>.</summary>
/// <param name="Name">How a reason names it, such as "breasts".</param>
/// <param name="Check">The check.</param>
/// <remarks>Null when no ray meets cloth.</remarks>
public sealed record CoverageTransparency(string Name, CoverageCheck Check) : CoverageMeasure(Name)
{
    public override IReadOnlyList<CoverageCheck> Checks => [Check];

    public override double? Value(Func<CoverageCheck, CoverageResult> result)
    {
        List<double> met = [.. (result(Check).Hits ?? []).Where(h => h.Blocked).Select(h => h.Alpha?.Transparency ?? 0)];
        return met.Count == 0 ? null : met.Average();
    }

    public override string Describe(double? value) => $"{Name} {(value is { } v ? Percent(v) : "unknown")} see-through";
}
