// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>A SkyPatcher line's keys as <c>sp::KeyTable</c> finds them (parsetable.h): at every <c>=</c> of every <c>:</c> token, by suffix.</summary>
internal sealed class SkyPatcherText
{
    // a UTF-8 byte order mark read byte by byte
    private const string Bom = "ï»¿";

    private readonly List<(int Start, int End)> _tokens = [];

    private SkyPatcherText(string line)
    {
        Line = line;
        var start = 0;
        for (var i = 0; i <= line.Length; i++)
        {
            if (i == line.Length || line[i] == ':')
            {
                _tokens.Add((start, i));
                start = i + 1;
            }
        }
    }

    /// <summary>A line as SkyPatcher reads it (utility.cpp:264-279); null for a blank or comment line.</summary>
    public static SkyPatcherText? Parse(string line)
    {
        if (line.StartsWith(Bom, StringComparison.Ordinal))
        {
            line = line[Bom.Length..];
        }
        // ';' starts a comment at the line's start or after a space or tab
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == ';' && (i == 0 || line[i - 1] is ' ' or '\t'))
            {
                line = line[..i];
                break;
            }
        }
        line = line.Trim(' ', '\t', '\r', '\n');
        return line.Length == 0 || line[0] == ';' ? null : new SkyPatcherText(line);
    }

    /// <summary>A list key's entries: trimmed, <c>none</c> dropped, a blank entry kept as empty; keys match in any case.</summary>
    public IReadOnlyList<string> List(string key) =>
        Find(key, exactCase: false) is { } value
            ? [.. value.Split(',').Where(p => p.Length > 0).Select(CText.Trim).Where(p => p != "none")]
            : [];

    /// <summary>The line as read, comment and surrounding space removed.</summary>
    public string Line { get; }

    /// <summary>A value key, trimmed; null when absent or <c>none</c>. The key's case must match.</summary>
    /// <param name="key">The key.</param>
    /// <param name="notAfter">Text that, right before the key and in any case, makes it another key, as <c>un</c> before weapon <c>equipSound</c>.</param>
    public string? Value(string key, string? notAfter = null) =>
        Find(key, exactCase: true, notAfter) is { } value && CText.Trim(value) is var trimmed && trimmed != "none" ? trimmed : null;

    /// <summary>A list key's value as written, trimmed; null when absent.</summary>
    public string? ListText(string key) => Find(key, exactCase: false) is { } value ? CText.Trim(value) : null;

    /// <summary>A <c>~text~</c> value: from the tilde after the <c>=</c> to the next tilde anywhere later, trimmed; null when absent or empty.</summary>
    public string? Tilde(string key)
    {
        foreach (var (equals, _) in Occurrences(key, exactCase: true))
        {
            var open = equals + 1;
            while (open < Line.Length && CText.IsSpace(Line[open]))
            {
                open++;
            }
            if (open < Line.Length && Line[open] == '~' && Line.AsSpan(open + 1).IndexOf('~') is var after and >= 0 && open + 1 + after is var close)
            {
                var text = CText.Trim(Line[(open + 1)..close]);
                if (text.Length > 0)
                {
                    return text;
                }
            }
        }
        return null;
    }

    /// <summary>Every key the line sets: the name before each <c>=</c>, letters and digits only.</summary>
    public IEnumerable<string> Keys()
    {
        foreach (var (start, end) in _tokens)
        {
            for (var i = start; i < end; i++)
            {
                if (Line[i] != '=')
                {
                    continue;
                }
                var right = i;
                while (right > start && CText.IsSpace(Line[right - 1]))
                {
                    right--;
                }
                var left = right;
                while (left > start && char.IsAsciiLetterOrDigit(Line[left - 1]))
                {
                    left--;
                }
                if (right > left)
                {
                    yield return Line[left..right];
                }
            }
        }
    }

    /// <summary>The value of the first token whose text before its first <c>=</c>, trimmed, is the key exactly, trimmed; null when none has a value.</summary>
    public string? Standalone(string key)
    {
        foreach (var (start, end) in _tokens)
        {
            var equals = Line.AsSpan(start, end - start).IndexOf('=') is var at and >= 0 ? start + at : -1;
            if (equals >= 0 && equals + 1 < end && CText.Trim(Line[start..equals]) == key)
            {
                return CText.Trim(Line[(equals + 1)..end]);
            }
        }
        return null;
    }

    /// <summary>A list of <c>~</c>-separated entries, each part trimmed of spaces only; empty parts and <c>none</c> kept.</summary>
    public IReadOnlyList<string[]> Entries(string key) =>
        Find(key, exactCase: false) is { } value ? [.. value.Split(',').Select(e => e.Split('~').Select(p => p.Trim(' ')).ToArray())] : [];

    // the first occurrence with a value; an empty one does not count
    private string? Find(string key, bool exactCase, string? notAfter = null)
    {
        foreach (var (equals, end) in Occurrences(key, exactCase, notAfter))
        {
            if (end > equals + 1)
            {
                return Line[(equals + 1)..end];
            }
        }
        return null;
    }

    // each '=' whose text before it, back to the token's start and less trailing space, ends with the key
    private IEnumerable<(int At, int End)> Occurrences(string key, bool exactCase, string? notAfter = null)
    {
        var comparison = exactCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        foreach (var (start, end) in _tokens)
        {
            for (var i = start; i < end; i++)
            {
                if (Line[i] != '=')
                {
                    continue;
                }
                var left = i;
                while (left > start && CText.IsSpace(Line[left - 1]))
                {
                    left--;
                }
                var at = left - key.Length;
                if (at >= start && string.Compare(Line, at, key, 0, key.Length, comparison) == 0
                    && (notAfter is null || at - notAfter.Length < start || string.Compare(Line, at - notAfter.Length, notAfter, 0, notAfter.Length, StringComparison.OrdinalIgnoreCase) != 0))
                {
                    yield return (i, end);
                }
            }
        }
    }
}
