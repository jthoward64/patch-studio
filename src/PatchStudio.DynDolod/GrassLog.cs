// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.DynDolod;

/// <summary>What FasterNGIO prints.</summary>
internal static partial class GrassLog
{
    /// <summary>The world it is at; null before the first.</summary>
    public static string? World(string printed) => WorldLine().Match(printed) is { Success: true } at ? at.Groups[1].Value : null;

    /// <summary>What it warned of.</summary>
    public static IReadOnlyList<string> Warnings(string printed) => [.. WarningLine().Matches(printed).Select(m => m.Groups[1].Value.Trim()).Distinct(StringComparer.Ordinal)];

    /// <summary>Why it gave up, or the last it said.</summary>
    public static string Failure(string printed) =>
        ErrorLine().Match(printed) is { Success: true } error ? error.Groups[1].Value.Trim() : printed.Split('\n')[^1].Trim();

    [GeneratedRegex(@"\] \[info\] world (.+) \([0-9A-F]{8}\): \d+ cell", RegexOptions.RightToLeft)]
    private static partial Regex WorldLine();

    [GeneratedRegex(@"\] \[warning\] (.+)")]
    private static partial Regex WarningLine();

    [GeneratedRegex(@"\] \[(?:error|critical)\] (.+)", RegexOptions.RightToLeft)]
    private static partial Regex ErrorLine();
}
