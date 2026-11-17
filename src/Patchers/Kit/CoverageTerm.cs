// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>A measure and the range its value must fall in.</summary>
/// <param name="Measure">The measure.</param>
/// <param name="AtLeast">The least value, in the measure's units.</param>
/// <param name="AtMost">The most value, in the measure's units.</param>
public sealed record CoverageTerm(CoverageMeasure Measure, double AtLeast = 0, double AtMost = double.PositiveInfinity)
{
    /// <summary>Whether a value falls in the range; an unknown one never does.</summary>
    /// <param name="value">The measure's value.</param>
    public bool Holds(double? value) => value is { } v && v >= AtLeast && v <= AtMost;
}
