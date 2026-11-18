// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>How much shows through the cloth a check's rays meet, from 0 to 1: the mean <see cref="HitAlpha.Transparency"/> of the first surface drawn, all where a ray passed only a cut-out's holes.</summary>
/// <param name="Name">How a reason names it, such as "breasts".</param>
/// <param name="Check">The check.</param>
/// <remarks>Null when no ray meets cloth.</remarks>
public sealed record CoverageTransparency(string Name, CoverageCheck Check) : CoverageMeasure(Name)
{
    public override IReadOnlyList<CoverageCheck> Checks => [Check];

    public override double? Value(CoverageReadings readings)
    {
        List<double> met = [.. (readings.Result(Check).Hits ?? []).Where(h => h.Drawn is not null || h.CutOut is not null).Select(h => h.Sheer?.Alpha.Transparency ?? (h.Blocked ? h.Alpha?.Transparency ?? 0 : 1))];
        return met.Count == 0 ? null : met.Average();
    }

    public override string Describe(double? value) => $"{Name} {(value is { } v ? Percent(v) : "unknown")} see-through";
}
