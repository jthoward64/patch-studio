// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>The share of a check's rays that met cloth.</summary>
/// <param name="Name">How a reason names it, such as "chest front".</param>
/// <param name="Check">The check.</param>
/// <param name="Cloth">Which cloth counts; opaque cloth at any distance when null.</param>
public sealed record CoverageShare(string Name, MeshShapeCheck Check, ClothFilter? Cloth = null) : MeshShapeMeasure(Name)
{
    public override IReadOnlyList<MeshShapeCheck> Checks => [Check];

    public override double? Value(MeshShapeReadings readings) => readings.Share(Cloth ?? ClothFilter.Opaque, Check);

    public override string Describe(double? value) => Strings.FormatCoverageCovered(Name, Percent(value));
}
