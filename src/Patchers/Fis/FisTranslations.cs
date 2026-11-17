// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS's category names, FallUI's and the game's interface strings, in the game's language or else English; the first file to define a key wins.</summary>
internal sealed partial class FisTranslations
{
    private static readonly string[] Shared = ["Interface/FallUI Inventory/Translation/FallUIInv_${LANGUAGE_CODE}.txt", "Interface/Translate_${LANGUAGE_CODE}.txt"];

    private readonly Dictionary<string, string> _strings = [with(StringComparer.OrdinalIgnoreCase)];

    /// <param name="modlist">Holds the files and names the language.</param>
    /// <param name="categories">FIS's translation file pattern, relative to <c>Interface/</c>, with <c>${LANGUAGE_CODE}</c>.</param>
    public FisTranslations(IModlistContext modlist, string? categories)
    {
        var code = modlist.Language.Equals("ENGLISH", StringComparison.OrdinalIgnoreCase) ? "en" : modlist.Language;
        foreach (var pattern in Shared.Prepend(categories is null ? null : "Interface/" + categories).OfType<string>())
        {
            if (!Read(modlist, pattern.Replace("${LANGUAGE_CODE}", code, StringComparison.Ordinal)))
            {
                Read(modlist, pattern.Replace("${LANGUAGE_CODE}", "en", StringComparison.Ordinal));
            }
        }
    }

    /// <summary>A name as FallUI shows it: <c>«${Key} &amp; ${Other}»</c> or <c>$Key</c> translated, else the key without its <c>$</c>.</summary>
    public string Text(string raw)
    {
        var text = raw.Trim().Trim('«', '»');
        if (text is ['$'] or ['$', not '{', ..])
        {
            return _strings.GetValueOrDefault(text) ?? text[1..];
        }
        return Key().Replace(text, m => _strings.GetValueOrDefault("$" + m.Groups[1].Value) ?? m.Groups[1].Value);
    }

    private bool Read(IModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path);
        if (stream is null)
        {
            return false;
        }
        using var reader = new StreamReader(stream, detectEncodingFromByteOrderMarks: true);
        while (reader.ReadLine() is { } line)
        {
            if (line.IndexOf('\t', StringComparison.Ordinal) is > 1 and var tab && line[0] == '$')
            {
                _strings.TryAdd(line[..tab], line[(tab + 1)..]);
            }
        }
        return true;
    }

    [GeneratedRegex(@"\$\{([^}]+)\}")]
    private static partial Regex Key();
}
