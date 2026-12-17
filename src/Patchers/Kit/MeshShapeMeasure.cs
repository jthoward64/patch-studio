// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>A value a mesh shape rule reads from one or more checks.</summary>
/// <param name="Name">How a reason names it, such as "chest front".</param>
public abstract record MeshShapeMeasure(string Name)
{
    /// <summary>The checks it is read from.</summary>
    public abstract IReadOnlyList<MeshShapeCheck> Checks { get; }

    /// <summary>The value; null when the skeleton lacks a check's bones.</summary>
    /// <param name="readings">What it reads.</param>
    public abstract double? Value(MeshShapeReadings readings);

    /// <summary>The value as a reason gives it.</summary>
    /// <param name="value">The value, as <see cref="Value"/> gave it.</param>
    public abstract string Describe(double? value);

    private protected static string Percent(double? value) => value is { } v ? Strings.FormatCoveragePercent((v * 100).ToString("F0", CultureInfo.CurrentCulture)) : Strings.CoverageUnknown;

    private protected static string Units(double? value, string missing) => value is { } v ? Strings.FormatCoverageUnits(v.ToString("F1", CultureInfo.CurrentCulture)) : missing;
}
