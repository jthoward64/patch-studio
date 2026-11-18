// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>An INI as SimpleIni 4.26 parses it (SimpleIni.h FindEntry), without multi-line values.</summary>
public static class IniFile
{
    /// <param name="modlist">The data folder.</param>
    /// <param name="path">The file.</param>
    /// <param name="keyOnly">Whether a line without <c>=</c> is a key, as with SimpleIni's AllowKeyOnly.</param>
    /// <returns>The sections in the order first seen, one repeated in any case merged into the first.</returns>
    /// <remarks>
    /// A header without <c>]</c> leaves SimpleIni's section pointer where the name began, so the keys after it fall in a section named by
    /// the raw text from there to the first end SimpleIni marks: the next key's, or the last line of the first comment block before it.
    /// </remarks>
    public static IReadOnlyList<IniSection> Read(IModlistContext modlist, string path, bool keyOnly)
    {
        using var stream = modlist.OpenFile(path)!;
        using var reader = new StreamReader(stream, Encoding.Latin1, detectEncodingFromByteOrderMarks: false);
        var text = reader.ReadToEnd();
        // a UTF-8 byte order mark read byte by byte
        if (text.StartsWith("ï»¿", StringComparison.Ordinal))
        {
            text = text[3..];
        }
        var sections = new List<(string Name, List<IniEntry> Entries)>();
        var current = Section("");
        int? unclosed = null;
        int? named = null;
        var inComments = false;
        var start = 0;
        for (var number = 1; start <= text.Length; number++)
        {
            var end = text.IndexOf('\n', start, StringComparison.Ordinal);
            end = end < 0 ? text.Length : end;
            var at = start;
            while (at < end && text[at] is ' ' or '\t' or '\r')
            {
                at++;
            }
            var line = text[at..end];
            start = end + 1;
            if (line.Length == 0)
            {
                continue;
            }
            if (line[0] is ';' or '#')
            {
                // a comment block ends where its last line's newline begins
                if (unclosed is not null && (named is null || inComments))
                {
                    (named, inComments) = (text[end - 1] == '\r' ? end - 1 : end, true);
                }
                continue;
            }
            inComments = false;
            if (line[0] == '[')
            {
                var close = line.IndexOf(']', StringComparison.Ordinal);
                if (close >= 0)
                {
                    (current, unclosed, named) = (Section(line[1..close].Trim(' ', '\t', '\r')), null, null);
                }
                else
                {
                    (unclosed, named) = (at + 1 + (line.Length - 1 - line[1..].TrimStart(' ', '\t').Length), null);
                }
                continue;
            }
            var equals = line.IndexOf('=', StringComparison.Ordinal);
            if (equals < 0 && !keyOnly)
            {
                continue;
            }
            var key = (equals < 0 ? line : line[..equals]).TrimEnd(' ', '\t', '\r');
            if (key.Length == 0)
            {
                continue;
            }
            if (unclosed is { } from)
            {
                (current, unclosed, named) = (Section(text[from..(named ?? (at + key.Length))]), null, null);
            }
            current.Entries.Add(new IniEntry(new RuleSource(path, number), key, equals < 0 ? null : line[(equals + 1)..].Trim(' ', '\t', '\r')));
        }
        return [.. sections.Select(s => new IniSection(s.Name, s.Entries))];

        (string Name, List<IniEntry> Entries) Section(string name)
        {
            var found = sections.FindIndex(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (found >= 0)
            {
                return sections[found];
            }
            var added = (name, new List<IniEntry>());
            sections.Add(added);
            return added;
        }
    }
}
