// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>How far a heels framework raises the wearer, in game units, as the armor's meshes record it for one.</summary>
/// <param name="Name">How a reason names it.</param>
public sealed record FrameworkHeel(string Name) : CoverageMeasure(Name)
{
    public override IReadOnlyList<CoverageCheck> Checks => [];

    public override double? Value(CoverageReadings readings) => readings.HeelHeight?.Invoke();

    public override string Describe(double? value) =>
        $"{Name} {(value is { } v ? v.ToString("F1", CultureInfo.InvariantCulture) + " units" : "none")}";
}
