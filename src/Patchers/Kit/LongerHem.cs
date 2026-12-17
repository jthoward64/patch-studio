// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>How far a skirt hangs: its hem round the leg, or where panels before or behind reach well past it, as a dress slit up the front does.</summary>
/// <param name="Round">The hem round the leg.</param>
/// <param name="Panels">The hem by the leg's front and back only.</param>
public sealed record LongerHem(CoverageHem Round, CoverageHem Panels) : MeshShapeMeasure(Round.Name)
{
    public override IReadOnlyList<MeshShapeCheck> Checks => [.. Round.Checks, .. Panels.Checks];

    // panels reaching this much further down the leg than the hem round it are a slit skirt's, not a flared one's
    private const double SlitReach = 0.3;

    public override double? Value(MeshShapeReadings readings) =>
        Round.Value(readings) is { } round ? (Panels.Value(readings) is { } panels && panels - round >= SlitReach ? panels : round) : null;

    public override string Describe(double? value) => Round.Describe(value);
}
