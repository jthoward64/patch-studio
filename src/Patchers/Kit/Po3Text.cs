// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Patchers.Kit;

/// <summary>The patterns powerof3's frameworks sanitize config text with (SPID and FLM).</summary>
/// <remarks>Whitespace is <c>\s</c> as SPID's ECMAScript regex and FLM's boost regex in the "C" locale read ASCII text.</remarks>
public static partial class Po3Text
{
    /// <summary>A <c>|</c> with the whitespace around it.</summary>
    [GeneratedRegex(@"[ \t\n\v\f\r]*\|[ \t\n\v\f\r]*", RegexOptions.CultureInvariant)]
    public static partial Regex Bar();

    /// <summary>A <c>,</c> with the whitespace around it.</summary>
    [GeneratedRegex(@"[ \t\n\v\f\r]*,[ \t\n\v\f\r]*", RegexOptions.CultureInvariant)]
    public static partial Regex Comma();

    /// <summary>A <c>0x</c> form ID's leading zeros, the digits after them as group 2.</summary>
    [GeneratedRegex("(0x00+)([0-9a-fA-F]+)", RegexOptions.CultureInvariant)]
    public static partial Regex Zeros();
}
