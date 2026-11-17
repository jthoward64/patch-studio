// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Core.GameSetup;

internal sealed record ModListEntry(string Name, bool Enabled);

/// <summary>Reads a Mod Organizer 2 style <c>modlist.txt</c>.</summary>
internal static class ModList
{
    public static IReadOnlyList<ModListEntry> Load(string path) => Parse(File.ReadAllLines(path, Encoding.UTF8));

    /// <returns>
    /// Mods lowest priority first, separators and overwrite omitted. A repeated line is ignored; a name repeated in
    /// another case keeps its first line's priority and its last line's state.
    /// </returns>
    public static IReadOnlyList<ModListEntry> Parse(IEnumerable<string> lines)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var positions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var entries = new List<ModListEntry>();
        foreach (var line in lines)
        {
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }
            var (name, enabled) = line[0] switch
            {
                '-' => (line[1..].Trim(), false),
                '+' or '*' => (line[1..].Trim(), true),
                _ => (line.Trim(), true),
            };
            if (name.Length == 0
                || name.EndsWith("_separator", StringComparison.Ordinal)
                || name.Equals("overwrite", StringComparison.OrdinalIgnoreCase)
                || !seen.Add(name))
            {
                continue;
            }
            if (positions.TryGetValue(name, out var position))
            {
                entries[position] = entries[position] with { Enabled = enabled };
                continue;
            }
            positions[name] = entries.Count;
            entries.Add(new ModListEntry(name, enabled));
        }
        entries.Reverse();
        return entries;
    }
}
