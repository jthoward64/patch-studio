// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace PatchStudio.Patchers.Fis;

/// <summary>The pattern FallUI finds a tag at the start of a name with, as its <c>setupTagDetection</c> picks it; one that does not parse or
/// runs too long finds no tag in any name.</summary>
internal sealed class FisTagPattern
{
    private const string AnyBracket = @"^[\[\|\(\{](.+?)[\}\)\|\]] ?";

    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(250);

    private readonly string _pattern;
    private readonly ILogger _log;

    // null once the pattern cannot be used
    private Regex? _regex;

    private FisTagPattern(string pattern, ILogger log)
    {
        _pattern = pattern;
        _log = log;
        try
        {
            _regex = new Regex(pattern, RegexOptions.CultureInvariant, Timeout);
        }
        catch (ArgumentException e)
        {
            log.UnusablePattern(pattern, e);
        }
    }

    /// <param name="wrapper">The <c>tagWrapper</c> of the last <c>&lt;config&gt;</c> to set one; null when none did.</param>
    /// <param name="mcm">FallUI's own setting, which overrides the wrapper.</param>
    /// <param name="log">Where a pattern that cannot be used is logged.</param>
    public static FisTagPattern For(string? wrapper, FisMcm mcm, ILogger log)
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
        return new FisTagPattern(pattern, log);
    }

    /// <summary>The match at the start of a name; null when there is none or the pattern cannot be used.</summary>
    public Match? Match(string name)
    {
        if (_regex is not { } regex)
        {
            return null;
        }
        try
        {
            return regex.Match(name) is { Success: true } match ? match : null;
        }
        catch (RegexMatchTimeoutException e)
        {
            if (Interlocked.Exchange(ref _regex, null) is not null)
            {
                _log.UnusablePattern(_pattern, e);
            }
            return null;
        }
    }
}
