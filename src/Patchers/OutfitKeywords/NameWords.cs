// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Finds a rule's words in a name, matching Outfit Keyword Tagger.</summary>
/// <param name="rule">The rule.</param>
internal sealed class NameWords(NameRule rule)
{
    private readonly string[] _words = [.. rule.Words.Select(LowerAscii).Where(w => w.Length > 0)];
    private readonly string[] _unless = [.. (rule.Not ?? []).Select(LowerAscii)];

    public NameRule Rule => rule;

    /// <summary>A word found in the name, outside the rule's longer forms; ASCII words count only as whole words.</summary>
    /// <param name="lowered">The name, through <see cref="LowerAscii"/>.</param>
    public string? Find(string lowered) => _words.FirstOrDefault(word => Matches(lowered, word));

    /// <returns>The text with its ASCII capitals lowered.</returns>
    public static string LowerAscii(string text) => string.Create(text.Length, text, static (span, text) =>
    {
        for (var i = 0; i < text.Length; i++)
        {
            span[i] = char.IsAsciiLetterUpper(text[i]) ? (char)(text[i] | 0x20) : text[i];
        }
    });

    private bool Matches(string name, string word)
    {
        var ascii = word.All(char.IsAscii);
        for (var at = name.IndexOf(word, StringComparison.Ordinal); at >= 0; at = name.IndexOf(word, at + 1, StringComparison.Ordinal))
        {
            var end = at + word.Length;
            var whole = !ascii || ((at == 0 || !IsWordChar(name[at - 1])) && (end >= name.Length || !IsWordChar(name[end])));
            if (whole && !Inside(name, at, end))
            {
                return true;
            }
        }
        return false;
    }

    private bool Inside(string name, int start, int end)
    {
        foreach (var longer in _unless)
        {
            for (var at = name.IndexOf(longer, StringComparison.Ordinal); at >= 0; at = name.IndexOf(longer, at + 1, StringComparison.Ordinal))
            {
                if (at <= start && at + longer.Length >= end)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static bool IsWordChar(char c) => char.IsAsciiLetterOrDigit(c);
}
