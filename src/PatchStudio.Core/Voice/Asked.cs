// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Voice;

/// <summary>What a condition's comparison asks of its test.</summary>
internal static class Asked
{
    private const double Tolerance = 0.001;

    /// <summary>Whether the comparison asks for the test to be true: equal to 1, or not equal to 0.</summary>
    /// <param name="equal">True for equal to, false for not equal to, null for any other comparison.</param>
    /// <param name="value">What the test is compared with; null when that is not known.</param>
    public static bool True(bool? equal, double? value) => equal is { } same && value is { } with && Math.Abs(with - (same ? 1 : 0)) < Tolerance;
}
