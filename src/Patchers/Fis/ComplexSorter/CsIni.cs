// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>
/// An INI file's sections in file order, each line split at its first <c>=</c>, as <c>TIniFile.ReadSectionValues</c> reads them through
/// Windows' profile functions: a key repeated in a section, ignoring case, is listed again with the value of its first line.
/// </summary>
internal sealed class CsIni
{
    private readonly List<(string Name, List<(string Key, string Value)> Lines)> _sections = [];

    public IEnumerable<(string Name, IReadOnlyList<(string Key, string Value)> Lines)> Sections =>
        _sections.Select(s => (s.Name, (IReadOnlyList<(string, string)>)s.Lines));

    /// <summary>A section's lines; empty when there is none. Section names ignore case, and the first of a name is the one read.</summary>
    public IReadOnlyList<(string Key, string Value)> Section(string name) =>
        _sections.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)).Lines ?? [];

    public string? Get(string section, string key) =>
        Section(section).FirstOrDefault(l => string.Equals(l.Key, key, StringComparison.OrdinalIgnoreCase)) is { Key: not null } line ? line.Value : null;

    public static CsIni Read(TextReader reader)
    {
        var ini = new CsIni();
        List<(string, string)>? lines = null;
        Dictionary<string, string> firsts = [with(StringComparer.OrdinalIgnoreCase)];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } raw)
        {
            var line = raw.Trim().TrimStart('﻿');
            if (line.Length == 0 || line[0] == ';')
            {
                continue;
            }
            if (line[0] == '[' && line.IndexOf(']', StringComparison.Ordinal) is > 0 and var close)
            {
                var name = line[1..close].Trim();
                lines = seen.Add(name) ? [] : null;
                firsts = [with(StringComparer.OrdinalIgnoreCase)];
                if (lines is not null)
                {
                    ini._sections.Add((name, lines));
                }
                continue;
            }
            if (lines is not null && line.IndexOf('=', StringComparison.Ordinal) is > 0 and var equals)
            {
                var key = line[..equals].Trim();
                var value = Unquoted(line[(equals + 1)..].Trim());
                lines.Add((key, firsts.TryAdd(key, value) ? value : firsts[key]));
            }
        }
        return ini;
    }

    private static string Unquoted(string value) => value.Length > 1 && value[0] is '"' or '\'' && value[^1] == value[0] ? value[1..^1] : value;
}
