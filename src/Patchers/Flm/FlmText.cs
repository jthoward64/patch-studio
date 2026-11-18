// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>FLM's text handling (Utility.hpp:98-148, CLibUtil string.hpp <c>split</c>).</summary>
internal static partial class FlmText
{
    /// <summary>A value as <c>Sanitize</c> leaves it: no space around <c>|</c> or <c>,</c>, leading zeros of hex IDs dropped, and
    /// <c>0x02</c> and <c>0x04</c> IDs of six more digits moved to Dawnguard and Dragonborn.</summary>
    public static string Sanitize(string value)
    {
        var sanitized = Po3Text.Bar().Replace(value, "|");
        sanitized = Po3Text.Comma().Replace(sanitized, ",");
        sanitized = Po3Text.Zeros().Replace(sanitized, "0x$2");
        sanitized = Dawnguard().Replace(sanitized, "0x$2~Dawnguard.esm");
        return Dragonborn().Replace(sanitized, "0x$2~Dragonborn.esm");
    }

    /// <summary>A filter as <c>SanitizeFilter</c> leaves it: no space around <c>,</c>, lower case.</summary>
    public static string SanitizeFilter(string filter) => AsciiText.Lower(Po3Text.Comma().Replace(filter, ","));

    /// <summary>As <c>std::views::split</c>: empty text gives no pieces; empty pieces, a trailing one included, are kept.</summary>
    public static string[] Split(string text, char delimiter) => text.Length == 0 ? [] : text.Split(delimiter);

    /// <summary>Whether every character is an ASCII letter, as C's <c>isalpha</c> sees it.</summary>
    public static bool IsAlpha(string text) => text.All(char.IsAsciiLetter);

    [GeneratedRegex("(0x0*2)([0-9a-f]{6})", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Dawnguard();

    [GeneratedRegex("(0x0*4)([0-9a-f]{6})", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Dragonborn();
}
