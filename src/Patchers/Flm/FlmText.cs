// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Patchers.Flm;

/// <summary>FLM's text handling (Utility.hpp:98-148, CLibUtil string.hpp <c>split</c>).</summary>
internal static partial class FlmText
{
    /// <summary>A value as <c>Sanitize</c> leaves it: no space around <c>|</c> or <c>,</c>, leading zeros of hex IDs dropped, and
    /// <c>0x02</c> and <c>0x04</c> IDs of six more digits moved to Dawnguard and Dragonborn.</summary>
    public static string Sanitize(string value)
    {
        var sanitized = Bar().Replace(value, "|");
        sanitized = Comma().Replace(sanitized, ",");
        sanitized = Zeros().Replace(sanitized, "0x$2");
        sanitized = Dawnguard().Replace(sanitized, "0x$2~Dawnguard.esm");
        return Dragonborn().Replace(sanitized, "0x$2~Dragonborn.esm");
    }

    /// <summary>A filter as <c>SanitizeFilter</c> leaves it: no space around <c>,</c>, lower case.</summary>
    public static string SanitizeFilter(string filter) => Lower(Comma().Replace(filter, ","));

    /// <summary>ASCII <c>tolower</c>.</summary>
    public static string Lower(string text) => string.Create(text.Length, text, static (span, source) =>
    {
        for (var i = 0; i < source.Length; i++)
        {
            span[i] = char.IsAsciiLetterUpper(source[i]) ? (char)(source[i] | 0x20) : source[i];
        }
    });

    /// <summary>As <c>std::views::split</c>: empty text gives no pieces; empty pieces, a trailing one included, are kept.</summary>
    public static string[] Split(string text, char delimiter) => text.Length == 0 ? [] : text.Split(delimiter);

    /// <summary>Whether every character is an ASCII letter, as C's <c>isalpha</c> sees it.</summary>
    public static bool IsAlpha(string text) => text.All(char.IsAsciiLetter);

    // boost's \s in the "C" locale
    [GeneratedRegex(@"[ \t\n\v\f\r]*\|[ \t\n\v\f\r]*", RegexOptions.CultureInvariant)]
    private static partial Regex Bar();

    [GeneratedRegex(@"[ \t\n\v\f\r]*,[ \t\n\v\f\r]*", RegexOptions.CultureInvariant)]
    private static partial Regex Comma();

    [GeneratedRegex("(0x00+)([0-9a-fA-F]+)", RegexOptions.CultureInvariant)]
    private static partial Regex Zeros();

    [GeneratedRegex("(0x0*2)([0-9a-f]{6})", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Dawnguard();

    [GeneratedRegex("(0x0*4)([0-9a-f]{6})", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Dragonborn();
}
