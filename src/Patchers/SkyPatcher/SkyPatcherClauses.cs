// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>A line's clauses as SkyPatcher tokenises them (<c>parsetable.h</c>, <c>utility.cpp</c>).</summary>
internal sealed class SkyPatcherClauses
{
    private readonly List<(string Key, string Value)> _clauses = [];

    public SkyPatcherClauses(string line)
    {
        line = line.TrimStart('﻿');
        // ';' starts a comment at the line's start or after a space or tab
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == ';' && (i == 0 || line[i - 1] is ' ' or '\t'))
            {
                line = line[..i];
                break;
            }
        }
        foreach (var clause in line.Split(':'))
        {
            var equals = clause.IndexOf('=', StringComparison.Ordinal);
            if (equals > 0)
            {
                _clauses.Add((clause[..equals].Trim(), clause[(equals + 1)..].Trim()));
            }
        }
    }

    public IEnumerable<string> Keys => _clauses.Select(c => c.Key);

    /// <summary>A list key's entries, case-insensitive key, first occurrence, <c>none</c> dropped.</summary>
    public IReadOnlyList<string> List(string key) =>
        _clauses.FirstOrDefault(c => c.Key.Equals(key, StringComparison.OrdinalIgnoreCase)).Value is { } value
            ? [.. value.Split(',').Select(v => v.Trim()).Where(v => v.Length > 0 && !v.Equals("none", StringComparison.OrdinalIgnoreCase))]
            : [];

    /// <summary>A single-value key, matched case-sensitively; null when absent or <c>none</c>.</summary>
    public string? Value(string key) =>
        _clauses.FirstOrDefault(c => c.Key == key).Value is { } value && !value.Equals("none", StringComparison.OrdinalIgnoreCase) ? value : null;

    /// <summary>A <c>~text~</c> value's text; null when absent or not so wrapped.</summary>
    public string? Tilde(string key) =>
        Value(key) is ['~', .. var inner, '~'] && inner.Length > 0 && !inner.Contains('~', StringComparison.Ordinal) ? new string(inner) : null;
}
