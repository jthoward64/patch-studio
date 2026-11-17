// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Finds a rule's words in a name, matching Outfit Keyword Tagger.</summary>
internal static class NameWords
{
    /// <summary>A word found in the name, outside the rule's longer forms; ASCII words count only as whole words.</summary>
    public static string? Find(string name, NameRule rule)
    {
        var lowered = LowerAscii(name);
        var unless = rule.Not?.Select(LowerAscii).ToList() ?? [];
        return rule.Words.Select(LowerAscii).FirstOrDefault(word => word.Length > 0 && Matches(lowered, word, unless));
    }

    private static bool Matches(string name, string word, List<string> unless)
    {
        var ascii = word.All(char.IsAscii);
        for (var at = name.IndexOf(word, StringComparison.Ordinal); at >= 0; at = name.IndexOf(word, at + 1, StringComparison.Ordinal))
        {
            var end = at + word.Length;
            var whole = !ascii || ((at == 0 || !IsWordChar(name[at - 1])) && (end >= name.Length || !IsWordChar(name[end])));
            if (whole && !Inside(name, at, end, unless))
            {
                return true;
            }
        }
        return false;
    }

    private static bool Inside(string name, int start, int end, List<string> unless) =>
        unless.Any(longer =>
        {
            for (var at = name.IndexOf(longer, StringComparison.Ordinal); at >= 0; at = name.IndexOf(longer, at + 1, StringComparison.Ordinal))
            {
                if (at <= start && at + longer.Length >= end)
                {
                    return true;
                }
            }
            return false;
        });

    private static bool IsWordChar(char c) => char.IsAsciiLetterOrDigit(c);

    private static string LowerAscii(string text) => string.Concat(text.Select(c => char.IsAsciiLetterUpper(c) ? char.ToLowerInvariant(c) : c));
}
