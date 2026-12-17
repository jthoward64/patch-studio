// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>The mean of several checks' shares of rays that met cloth: each part counted alike, however large.</summary>
/// <param name="Name">How a reason names it, such as "torso".</param>
/// <param name="Shares">The checks, each with which cloth counts.</param>
/// <remarks>The mean of those known; null only when none is.</remarks>
public sealed record CoverageMeanShare(string Name, IReadOnlyList<CoverageShare> Shares) : MeshShapeMeasure(Name)
{
    public override IReadOnlyList<MeshShapeCheck> Checks => [.. Shares.Select(s => s.Check)];

    public override double? Value(MeshShapeReadings readings) =>
        Shares.Select(s => s.Value(readings)).OfType<double>().ToList() is { Count: > 0 } known ? known.Average() : null;

    public override string Describe(double? value) => Strings.FormatCoverageCovered(Name, Percent(value));
}
