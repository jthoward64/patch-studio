// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>How much of what a check's rays meet is modelled solid: the share of the rays meeting cloth that leave the same shape again soon after.</summary>
/// <param name="Name">How a reason names it, such as "chest".</param>
/// <param name="Check">The check.</param>
/// <remarks>Near 0 where the rays meet only single sheets, as most clothes are modelled; null where they meet nothing.</remarks>
public sealed record CoverageSolid(string Name, MeshShapeCheck Check) : MeshShapeMeasure(Name)
{
    public override IReadOnlyList<MeshShapeCheck> Checks => [Check];

    public override double? Value(MeshShapeReadings readings)
    {
        List<RayHit> met = [.. (readings.Result(Check).Hits ?? []).Where(h => h.Distance is not null)];
        return met.Count == 0 ? null : met.Count(h => h.Through is not null) / (double)met.Count;
    }

    public override string Describe(double? value) =>
        Strings.FormatCoverageSolid(Name, Percent(value));
}
