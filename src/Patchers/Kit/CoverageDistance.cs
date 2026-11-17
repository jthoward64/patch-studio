// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>How far along a check's rays cloth is, in game units: the median over the rays that meet it.</summary>
/// <param name="Name">How a reason names it, such as "under the left toes".</param>
/// <param name="Check">The check.</param>
/// <param name="Cloth">Which cloth counts; opaque cloth at any distance when null.</param>
/// <remarks>Null when no ray meets cloth that counts.</remarks>
public sealed record CoverageDistance(string Name, CoverageCheck Check, ClothFilter? Cloth = null) : CoverageMeasure(Name)
{
    public override IReadOnlyList<CoverageCheck> Checks => [Check];

    public override double? Value(Func<CoverageCheck, CoverageResult> result)
    {
        var cloth = Cloth ?? ClothFilter.Opaque;
        List<double> distances = [.. (result(Check).Hits ?? []).Where(cloth.Counts).Select(h => (double)h.Distance!.Value).Order()];
        return distances.Count == 0 ? null : distances.Count % 2 == 1 ? distances[distances.Count / 2] : (distances[(distances.Count / 2) - 1] + distances[distances.Count / 2]) / 2;
    }

    public override string Describe(double? value) =>
        $"{Name} {(value is { } v ? v.ToString("F1", CultureInfo.InvariantCulture) + " units" : "unknown")} away";
}
