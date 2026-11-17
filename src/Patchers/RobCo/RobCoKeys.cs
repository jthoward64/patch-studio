// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>Finds keys in a RobCo line as <c>regexSearchParameter</c> does: case-insensitive, at the line's start or after a colon.</summary>
internal static partial class RobCoKeys
{
    /// <summary>The value of a key, up to the next colon; null when the key is absent.</summary>
    public static string? Value(string line, string key)
    {
        foreach (Match match in Patterns.Of(Regex.Escape(key) + @"\s*=([^:]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Matches(line))
        {
            if (Anchored(line, match.Index))
            {
                return match.Groups[1].Value.Trim();
            }
        }
        return null;
    }

    /// <summary>The name in <c>fullName=~...~</c>; null when absent.</summary>
    public static string? FullName(string line)
    {
        foreach (Match match in FullNamePattern().Matches(line))
        {
            if (Anchored(line, match.Index))
            {
                return match.Groups[1].Value;
            }
        }
        return null;
    }

    /// <summary>Every key the line sets, as RobCo would find them.</summary>
    public static IEnumerable<string> All(string line) =>
        AnyKey().Matches(line).Where(m => Anchored(line, m.Index)).Select(m => m.Groups[1].Value);

    /// <summary>A comma-separated list's entries, without <c>none</c>.</summary>
    public static IReadOnlyList<string> List(string? value) =>
        value is null ? [] : [.. value.Split(',').Select(v => v.Trim()).Where(v => v.Length > 0 && v != "none")];

    private static bool Anchored(string line, int index)
    {
        var before = line[..index].TrimEnd();
        return before.Length == 0 || before[^1] == ':';
    }

    [GeneratedRegex(@"fullName\s*=\s*~([^~]+?)\s*~", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FullNamePattern();

    [GeneratedRegex(@"([A-Za-z]+)\s*=")]
    private static partial Regex AnyKey();
}
