// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>How much of the cloth a check's rays meet is sheer: the share of the rays meeting any cloth whose cloth hides too little to count as opaque.</summary>
/// <param name="Name">How a reason names it, such as "breasts".</param>
/// <param name="Check">The check.</param>
/// <remarks>Null where the rays meet no cloth.</remarks>
public sealed record CoverageSheerShare(string Name, MeshShapeCheck Check) : MeshShapeMeasure(Name)
{
    private static readonly ClothFilter AnyCloth = new(ClothOpacity.Any);

    public override IReadOnlyList<MeshShapeCheck> Checks => [Check];

    public override double? Value(MeshShapeReadings readings)
    {
        List<RayHit> met = [.. (readings.Result(Check).Hits ?? []).Where(AnyCloth.Counts)];
        return met.Count == 0 ? null : met.Count(h => !ClothFilter.Opaque.Counts(h)) / (double)met.Count;
    }

    public override string Describe(double? value) => Strings.FormatCoverageSheerShare(Name, Percent(value));
}
