// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>How thick the cloth a check's rays meet is, in game units: the median over the rays that leave it again soon after.</summary>
/// <param name="Name">How a reason names it, such as "chest".</param>
/// <param name="Check">The check.</param>
/// <remarks>0 where the rays meet only single sheets, as most clothes are modelled; null where they meet nothing.</remarks>
public sealed record CoverageThickness(string Name, CoverageCheck Check) : CoverageMeasure(Name)
{
    public override IReadOnlyList<CoverageCheck> Checks => [Check];

    public override double? Value(CoverageReadings readings)
    {
        List<double> thickness = [.. (readings.Result(Check).Hits ?? []).Where(h => h.Distance is not null).Select(h => (double)((h.Through ?? h.Distance!.Value) - h.Distance!.Value)).Order()];
        return thickness.Count == 0 ? null : thickness[thickness.Count / 2];
    }

    public override string Describe(double? value) =>
        $"{Name} {(value is { } v ? v.ToString("F1", CultureInfo.InvariantCulture) + " units" : "unknown")} thick";
}
