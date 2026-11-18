// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>An INI as SimpleIni reads it for KID (4.26) and FLM (4.19), multikey and without multi-line values: the unnamed section's keys, every one kept, ordered by key name.</summary>
public static class SimpleIni
{
    /// <param name="modlist">The data folder.</param>
    /// <param name="path">The file.</param>
    /// <returns>Each entry with its line, in the order the framework meets them: by key name in any case, file order among equal keys.</returns>
    public static IEnumerable<(RuleSource Source, string Key, string Value)> Read(IModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path)!;
        using var reader = new StreamReader(stream, Encoding.Latin1, detectEncodingFromByteOrderMarks: false);
        var text = reader.ReadToEnd();
        // a UTF-8 byte order mark read byte by byte
        if (text.StartsWith("ï»¿", StringComparison.Ordinal))
        {
            text = text[3..];
        }
        var entries = new List<(RuleSource Source, string Key, string Value)>();
        var section = "";
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimStart(' ', '\t', '\r', '\n');
            if (line.Length == 0 || line[0] is ';' or '#')
            {
                continue;
            }
            if (line[0] == '[')
            {
                var close = line.IndexOf(']', StringComparison.Ordinal);
                section = (close < 0 ? line[1..] : line[1..close]).Trim(' ', '\t', '\r', '\n');
                continue;
            }
            var equals = line.IndexOf('=', StringComparison.Ordinal);
            var key = equals < 0 ? "" : line[..equals].TrimEnd(' ', '\t', '\r', '\n');
            // only keys outside any named section count
            if (section.Length == 0 && key.Length > 0)
            {
                entries.Add((new RuleSource(path, i + 1), key, line[(equals + 1)..].Trim(' ', '\t', '\r', '\n')));
            }
        }
        return entries.OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase);
    }
}
