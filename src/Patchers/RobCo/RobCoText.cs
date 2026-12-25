// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>A RobCo line's keys as <c>regexSearchParameter</c> finds them (utility.cpp:27-57): the first hit at the line's start or after a colon.</summary>
/// <param name="line">The line, as read.</param>
internal sealed partial class RobCoText(string line)
{
    /// <summary>A key's value up to the next colon, as written; null when no anchored <c>key=value</c> exists.</summary>
    /// <param name="key">The key.</param>
    /// <param name="caseSensitive">Whether the key's case must match, as for weapon, npc and object mod <c>fullName</c>.</param>
    public string? Raw(string key, bool caseSensitive = false)
    {
        var options = caseSensitive ? RegexOptions.CultureInvariant : RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        foreach (Match match in Patterns.Of(Regex.Escape(key) + @"\s*=([^:]+)", options).Matches(line))
        {
            if (Anchored(match.Index))
            {
                return match.Groups[1].Value;
            }
        }
        return null;
    }

    /// <summary>A scalar as <c>extractValueString</c> reads it: trimmed; null when absent or <c>none</c>, which RobCo cannot tell apart.</summary>
    public string? Value(string key) => Raw(key) is { } raw && CText.Trim(raw) is var value && value != "none" ? value : null;

    /// <summary>A scalar with every space removed, as <c>chance</c> and the leveled list switches are read.</summary>
    public string? Squeezed(string key) => Value(key) is { } value ? string.Concat(value.Where(c => !CText.IsSpace(c))) : null;

    /// <summary>A list as <c>extractForms</c> reads it: each comma-separated entry trimmed, <c>none</c> dropped, a blank entry kept as empty.</summary>
    public IReadOnlyList<string> List(string key) =>
        Raw(key) is { } raw ? [.. Entries().Matches(raw).Select(m => CText.Trim(m.Value)).Where(e => e != "none")] : [];

    /// <summary>A list as the object mod filters split it, with <c>std::getline</c>: each entry trimmed, blank ones and <c>none</c> kept (object_omod.cpp:74-201).</summary>
    public IReadOnlyList<string> Pieces(string key)
    {
        if (Raw(key) is not { } raw)
        {
            return [];
        }
        // getline gives nothing after a comma that ends the text
        var list = raw[^1] == ',' ? raw[..^1] : raw;
        return [.. list.Split(',').Select(CText.Trim)];
    }

    /// <summary>The name in <c>fullName=~...~</c>, trimmed; null when absent or <c>none</c>.</summary>
    /// <param name="caseSensitive">Whether the key's case must match.</param>
    public string? Name(bool caseSensitive)
    {
        var options = caseSensitive ? RegexOptions.CultureInvariant : RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        foreach (Match match in Patterns.Of(@"fullName\s*=\s*~([^~]+?)\s*~", options).Matches(line))
        {
            if (Anchored(match.Index))
            {
                var name = CText.Trim(match.Groups[1].Value);
                return name == "none" ? null : name;
            }
        }
        return null;
    }

    private bool Anchored(int index)
    {
        var i = index - 1;
        while (i >= 0 && CText.IsSpace(line[i]))
        {
            i--;
        }
        return i < 0 || line[i] == ':';
    }

    [GeneratedRegex("[^,]+")]
    private static partial Regex Entries();
}
