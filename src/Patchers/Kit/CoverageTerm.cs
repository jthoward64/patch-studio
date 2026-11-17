// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>A check and the share of its rays opaque cloth must block, or may block at most.</summary>
/// <param name="Name">How a reason names it, such as "chest front".</param>
/// <param name="Check">The check.</param>
/// <param name="AtLeast">The least share blocked, 0 to 1.</param>
/// <param name="AtMost">The most share blocked, 0 to 1.</param>
public sealed record CoverageTerm(string Name, CoverageCheck Check, double AtLeast = 0, double AtMost = 1)
{
    /// <summary>The share of a result's rays that met an opaque surface; null when the skeleton lacks the region's bones.</summary>
    /// <param name="result">The check's result.</param>
    public static double? Blocked(CoverageResult result) =>
        result.Hits is { Count: > 0 } hits ? hits.Count(h => h.Blocked && h.Alpha is not { Opaque: false }) / (double)hits.Count : null;
}
