// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>How high a shoe's heel is, in game units, from its underside's height at points along the foot, the ground at 0.</summary>
/// <param name="Name">How a reason names it, such as "left heel".</param>
/// <param name="Steps">Checks casting up at the underside from heel to toes.</param>
/// <remarks>
/// A mesh made for a heels framework sinks the whole shoe by the height the framework lifts its wearer; one made without
/// keeps the toes down and raises the arch. The higher of how far it sinks and how far its underside rises is the heel.
/// Only cloth below the foot's skin counts. Null when a step meets none.
/// </remarks>
public sealed record HeelHeight(string Name, IReadOnlyList<CoverageCheck> Steps) : CoverageMeasure(Name)
{
    public override IReadOnlyList<CoverageCheck> Checks => Steps;

    public override double? Value(CoverageReadings readings)
    {
        var heights = Steps.Select(s => Height(readings.Result(s))).ToList();
        return heights.Any(h => h is null) || heights.Count == 0 ? null : Math.Max(-heights.Min()!.Value, heights.Max()!.Value - heights.Min()!.Value);
    }

    public override string Describe(double? value) =>
        $"{Name} {(value is { } v ? v.ToString("F1", CultureInfo.InvariantCulture) + " units" : "unknown")} high";

    // where along each ray the cloth it meets sits, up and down
    private static double? Height(CoverageResult result)
    {
        List<double> heights = [.. (result.Hits ?? []).Where(BodyChecks.UnderFootCloth.Counts).Select(h => (double)(h.Ray.Origin.Z + (h.Ray.Direction.Z * BodyChecks.UnderFootCloth.Met(h)!.Value))).Order()];
        return heights.Count == 0 ? null : heights[heights.Count / 2];
    }
}
