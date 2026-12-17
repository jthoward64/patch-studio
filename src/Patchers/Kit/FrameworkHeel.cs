// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>How far a heels framework raises the wearer, in game units, as the armor's meshes record it for one.</summary>
/// <param name="Name">How a reason names it.</param>
public sealed record FrameworkHeel(string Name) : MeshShapeMeasure(Name)
{
    public override IReadOnlyList<MeshShapeCheck> Checks => [];

    public override double? Value(MeshShapeReadings readings) => readings.HeelHeight?.Invoke();

    public override string Describe(double? value) =>
        Strings.FormatMeshShapeFrameworkHeel(Name, Units(value, Strings.CoverageNone));
}
