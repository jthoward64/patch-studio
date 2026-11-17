// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>The English interface strings every <c>Interface/Translations/*_english.txt</c> defines.</summary>
internal sealed class Translations(IModlistContext modlist)
{
    private readonly Lazy<Dictionary<string, List<(string Text, string File)>>> _strings = new(() => Read(modlist));

    /// <summary>The text for a <c>$</c> key and where it came from; the key itself when no file, or files that disagree, define it.</summary>
    public (string Text, string Source) Translate(string key)
    {
        if (!_strings.Value.TryGetValue(key, out var found))
        {
            return (key, "no translation");
        }
        var texts = found.Select(f => f.Text).Distinct(StringComparer.Ordinal).ToList();
        return texts.Count == 1
            ? (texts[0], $"translated by {string.Join(", ", found.Select(f => f.File))}")
            : (key, $"translated differently by {string.Join(", ", found.Select(f => f.File))}");
    }

    // keys compare without case, as the engine's fixed strings do
    private static Dictionary<string, List<(string, string)>> Read(IModlistContext modlist)
    {
        var strings = new Dictionary<string, List<(string, string)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in modlist.FilesUnder("Interface/Translations").Where(p => p.EndsWith("_english.txt", StringComparison.OrdinalIgnoreCase)))
        {
            using var stream = modlist.OpenFile(path);
            if (stream is null)
            {
                continue;
            }
            using var reader = new StreamReader(stream, Encoding.Unicode, detectEncodingFromByteOrderMarks: true);
            var file = Path.GetFileName(path);
            while (reader.ReadLine() is { } line)
            {
                var tab = line.IndexOf('\t', StringComparison.Ordinal);
                if (tab > 1 && line[0] == '$')
                {
                    var key = line[..tab];
                    (strings.TryGetValue(key, out var list) ? list : strings[key] = []).Add((line[(tab + 1)..], file));
                }
            }
        }
        return strings;
    }
}
