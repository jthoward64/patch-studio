// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Ini;

/// <summary>The line structure INI dialects share: <c>[section]</c> headers, <c>key=value</c> lines, <c>;</c> and <c>#</c> comments.</summary>
/// <typeparam name="T">A decoded value.</typeparam>
/// <param name="defaultSection">The section of keys before any header.</param>
/// <param name="decodeName">Decodes a section or key name.</param>
/// <param name="decodeValue">Decodes the raw text after <c>=</c>.</param>
internal sealed class IniReader<T>(string defaultSection, Func<string, string> decodeName, Func<string, T> decodeValue)
{
    /// <summary>Adds the lines' values under <c>section/key</c>; a later value replaces an earlier one.</summary>
    public void Read(IEnumerable<string> lines, IDictionary<string, T> values)
    {
        var section = defaultSection;
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] is ';' or '#')
            {
                continue;
            }
            if (line[0] == '[' && line.IndexOf(']', StringComparison.Ordinal) is var end and > 0)
            {
                section = decodeName(line[1..end].Trim());
                continue;
            }
            var eq = line.IndexOf('=', StringComparison.Ordinal);
            if (eq > 0)
            {
                values[section + "/" + decodeName(line[..eq].Trim())] = decodeValue(line[(eq + 1)..]);
            }
        }
    }
}
