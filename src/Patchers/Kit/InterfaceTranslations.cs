// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>The interface strings in the game's language, as the game resolves a <c>$</c> key.</summary>
/// <remarks>
/// SKSE reads <c>Interface/Translations/&lt;plugin&gt;_&lt;language&gt;.txt</c> for each enabled plugin in load order, once the
/// interface loader exists; an SKSE plugin may read a file of its own name later, at data load (CraftingCategories
/// does). A key already present is kept, so the first file read wins. Only UTF-16 LE files with a byte order mark are
/// read. Keys compare without case, as the engine's cached strings do.
/// </remarks>
public sealed class InterfaceTranslations(IModlistContext modlist)
{
    private readonly Lazy<Dictionary<string, List<(string Text, string File, int Rank)>>> _strings = new(() => Read(modlist));

    /// <summary>The text for a <c>$</c> key and where it came from; the key itself when no file defines it.</summary>
    public (string Text, string Source) Translate(string key)
    {
        if (!_strings.Value.TryGetValue(key, out var found))
        {
            return (key, "no translation");
        }
        if (found.Where(f => f.Rank < int.MaxValue).OrderBy(f => f.Rank).FirstOrDefault() is { File: not null } first)
        {
            return (first.Text, $"translated by {first.File}, the first plugin's file to define it");
        }
        // files no plugin is named after apply only if an SKSE plugin reads them itself, after every plugin's file
        var texts = found.Select(f => f.Text).Distinct(StringComparer.Ordinal).ToList();
        return texts.Count == 1
            ? (texts[0], $"translated by {string.Join(", ", found.Select(f => f.File))}, which an SKSE plugin reads itself")
            : (string.Join(" or ", texts), $"translated differently by {string.Join(", ", found.Select(f => $"{f.File} ({f.Text})"))}, which SKSE plugins read themselves in an order not known here");
    }

    private static Dictionary<string, List<(string, string, int)>> Read(IModlistContext modlist)
    {
        var order = modlist.LoadOrder
            .Select((plugin, index) => (Name: Path.GetFileNameWithoutExtension(plugin.FileName.String), index))
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().index, StringComparer.OrdinalIgnoreCase);
        var strings = new Dictionary<string, List<(string, string, int)>>(StringComparer.OrdinalIgnoreCase);
        var suffix = $"_{modlist.Language}.txt";
        foreach (var path in modlist.FilesUnder("Interface/Translations").Where(p => p.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
        {
            using var stream = modlist.OpenFile(path);
            if (stream is null || stream.ReadByte() != 0xFF || stream.ReadByte() != 0xFE)
            {
                continue;
            }
            var file = Path.GetFileName(path);
            var rank = order.GetValueOrDefault(file[..^suffix.Length], int.MaxValue);
            using var reader = new StreamReader(stream, Encoding.Unicode, detectEncodingFromByteOrderMarks: false);
            while (reader.ReadLine() is { } line)
            {
                var tab = line.LastIndexOf('\t', StringComparison.Ordinal);
                if (tab > 1 && line[0] == '$')
                {
                    var key = line[..tab];
                    (strings.TryGetValue(key, out var list) ? list : strings[key] = []).Add((line[(tab + 1)..], file, rank));
                }
            }
        }
        return strings;
    }
}
