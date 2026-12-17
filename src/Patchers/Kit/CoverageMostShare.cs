// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>The largest share of rays that met cloth among several checks: covering any one of them that much.</summary>
/// <param name="Name">How a reason names it, such as "chest or belly".</param>
/// <param name="Shares">The checks, each with which cloth counts.</param>
/// <remarks>Null only when every share is unknown.</remarks>
public sealed record CoverageMostShare(string Name, IReadOnlyList<CoverageShare> Shares) : MeshShapeMeasure(Name)
{
    public override IReadOnlyList<MeshShapeCheck> Checks => [.. Shares.Select(s => s.Check)];

    public override double? Value(MeshShapeReadings readings) => Shares.Max(s => s.Value(readings));

    public override string Describe(double? value) => Strings.FormatCoverageCovered(Name, Percent(value));
}
