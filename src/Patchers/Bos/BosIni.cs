// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Bos;

/// <summary>A section of a BOS config with its lines, as BOS reads it.</summary>
/// <param name="Name">The name as first spelled; empty for lines before any header.</param>
/// <param name="Lines">Each line's key text with where it is, in file order.</param>
internal sealed record BosIniSection(string Name, IReadOnlyList<(RuleSource Source, string Text)> Lines);

/// <summary>A <c>_SWAP.ini</c> as SimpleIni 4.26 reads it for BOS: key-only lines, sections and lines in the order first seen, a section repeated
/// merged into the first, a line repeated in a section counted once (Manager.cpp:28-95, SimpleIni.h).</summary>
internal static class BosIni
{
    public static IReadOnlyList<BosIniSection> Read(IModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path)!;
        using var reader = new StreamReader(stream, Encoding.Latin1, detectEncodingFromByteOrderMarks: false);
        var text = reader.ReadToEnd();
        // a UTF-8 byte order mark read byte by byte
        if (text.StartsWith("ï»¿", StringComparison.Ordinal))
        {
            text = text[3..];
        }
        var sections = new List<(string Name, List<(RuleSource, string)> Lines, HashSet<string> Seen)>();
        var current = Section("");
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimStart(' ', '\t', '\r');
            if (line.Length == 0 || line[0] is ';' or '#')
            {
                continue;
            }
            if (line[0] == '[')
            {
                var close = line.IndexOf(']', StringComparison.Ordinal);
                if (close >= 0)
                {
                    current = Section(line[1..close].Trim(' ', '\t'));
                }
                continue;
            }
            // only the text before '=' is read, its trailing space trimmed
            var equals = line.IndexOf('=', StringComparison.Ordinal);
            var key = (equals < 0 ? line : line[..equals]).TrimEnd(' ', '\t', '\r');
            if (key.Length > 0 && current.Seen.Add(key))
            {
                current.Lines.Add((new RuleSource(path, i + 1), key));
            }
        }
        return [.. sections.Where(s => s.Lines.Count > 0).Select(s => new BosIniSection(s.Name, s.Lines))];

        (string Name, List<(RuleSource, string)> Lines, HashSet<string> Seen) Section(string name)
        {
            var found = sections.FindIndex(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (found >= 0)
            {
                return sections[found];
            }
            var added = (name, new List<(RuleSource, string)>(), new HashSet<string>(StringComparer.OrdinalIgnoreCase));
            sections.Add(added);
            return added;
        }
    }
}
