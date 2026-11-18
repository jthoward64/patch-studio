// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Patchers.Spid;

/// <summary>SPID's text handling (LookupConfigs.cpp:13-53, Parser.h:67-82, CLibUtil distribution.hpp and string.hpp).</summary>
internal static partial class SpidText
{
    /// <summary>The most sections a line has.</summary>
    public const int Sections = 7;

    /// <summary>A value as <c>sanitize</c> leaves it outside VR: a first <c> - </c> as <c>~</c> when there is none, no space around
    /// <c>|</c> or <c>,</c>, <c>00012345</c> as <c>0x12345</c>, and no leading zeros after <c>0x</c>.</summary>
    public static string Sanitize(string value)
    {
        var sanitized = value;
        if (!sanitized.Contains('~', StringComparison.Ordinal) && sanitized.IndexOf(" - ", StringComparison.Ordinal) is var dash and >= 0)
        {
            sanitized = sanitized[..dash] + "~" + sanitized[(dash + 3)..];
        }
        sanitized = Bar().Replace(sanitized, "|");
        sanitized = Comma().Replace(sanitized, ",");
        sanitized = FormId().Replace(sanitized, "0x$1");
        return Zeros().Replace(sanitized, "0x$2");
    }

    /// <summary>The value's sections, padded with empty ones; null for more than <see cref="Sections"/>.</summary>
    public static string[]? Split(string value)
    {
        var sections = value.Split('|');
        return sections.Length > Sections ? null : [.. sections, .. Enumerable.Repeat("", Sections - sections.Length)];
    }

    /// <summary>Whether a section says nothing: empty, or <c>NONE</c> in any case.</summary>
    public static bool IsNone(string section) => section.Length == 0 || section.Equals("NONE", StringComparison.OrdinalIgnoreCase);

    /// <summary>A list's pieces, empty ones kept.</summary>
    public static string[] List(string section, char separator) => section.Split(separator);

    // ECMAScript's \s on the ASCII text SPID reads
    [GeneratedRegex(@"[ \t\n\v\f\r]*\|[ \t\n\v\f\r]*", RegexOptions.CultureInvariant)]
    private static partial Regex Bar();

    [GeneratedRegex(@"[ \t\n\v\f\r]*,[ \t\n\v\f\r]*", RegexOptions.CultureInvariant)]
    private static partial Regex Comma();

    [GeneratedRegex(@"\b00+([0-9a-fA-F]{1,6})\b", RegexOptions.CultureInvariant | RegexOptions.ECMAScript)]
    private static partial Regex FormId();

    [GeneratedRegex("(0x00+)([0-9a-fA-F]+)", RegexOptions.CultureInvariant)]
    private static partial Regex Zeros();
}
