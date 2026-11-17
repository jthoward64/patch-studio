// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>The share of a check's rays that met cloth.</summary>
/// <param name="Name">How a reason names it, such as "chest front".</param>
/// <param name="Check">The check.</param>
/// <param name="Cloth">Which cloth counts; opaque cloth at any distance when null.</param>
public sealed record CoverageShare(string Name, CoverageCheck Check, ClothFilter? Cloth = null) : CoverageMeasure(Name)
{
    public override IReadOnlyList<CoverageCheck> Checks => [Check];

    public override double? Value(Func<CoverageCheck, CoverageResult> result) => (Cloth ?? ClothFilter.Opaque).Share(result(Check));

    public override string Describe(double? value) => $"{Name} {(value is { } v ? Percent(v) : "unknown")} covered";
}
