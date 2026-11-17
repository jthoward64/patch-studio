// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;

namespace PatchStudio.Patchers.Fis;

/// <summary>The pattern FallUI finds a tag at the start of a name with, as its <c>setupTagDetection</c> picks it.</summary>
internal static class FisTagPattern
{
    private const string AnyBracket = @"^[\[\|\(\{](.+?)[\}\)\|\]] ?";

    /// <param name="wrapper">The <c>tagWrapper</c> of the last <c>&lt;config&gt;</c> to set one; null when none did.</param>
    /// <param name="mcm">FallUI's own setting, which overrides the wrapper.</param>
    public static Regex For(string? wrapper, FisMcm mcm)
    {
        var mode = int.TryParse(mcm.Get("FallUI", "Itemlist", "iItemTagDetectMode"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var set) ? set : 0;
        if (mode == 0 && !string.IsNullOrEmpty(wrapper))
        {
            mode = Math.Max(0, Array.IndexOf(["", "CUSTOM", "SQUARE_BRACKET", "BRACKETS", "BRACKETS_PIPE"], wrapper));
        }
        var pattern = mode switch
        {
            1 => mcm.Get("FallUI", "Itemlist", "sItemTagDetectRegExp") ?? AnyBracket,
            2 => @"^\[(.+?)\] ?",
            3 => @"^[\[\(\{](.+?)[\}\)\]] ?",
            _ => AnyBracket,
        };
        return new Regex(pattern, RegexOptions.CultureInvariant);
    }
}
