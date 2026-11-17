// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>A value from 0 to 1 a coverage rule reads from one or more checks.</summary>
/// <param name="Name">How a reason names it, such as "chest front".</param>
public abstract record CoverageMeasure(string Name)
{
    /// <summary>The checks it is read from.</summary>
    public abstract IReadOnlyList<CoverageCheck> Checks { get; }

    /// <summary>The value; null when the skeleton lacks a check's bones.</summary>
    /// <param name="result">Each of its checks' results.</param>
    public abstract double? Value(Func<CoverageCheck, CoverageResult> result);

    /// <summary>The value as a reason gives it.</summary>
    /// <param name="value">The value, as <see cref="Value"/> gave it.</param>
    public abstract string Describe(double? value);

    private protected static string Percent(double value) => (value * 100).ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + "%";
}
