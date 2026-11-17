// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Patchers.Kit;

public static class DisplayNames
{
    /// <summary>Words from an editor ID: <c>ArmorMaterialIronBanded</c> less <c>ArmorMaterial</c> is "Iron Banded".</summary>
    public static string FromEditorId(string editorId, string prefix = "")
    {
        var rest = editorId.StartsWith(prefix, StringComparison.Ordinal) ? editorId[prefix.Length..] : editorId;
        var words = new StringBuilder();
        for (var i = 0; i < rest.Length; i++)
        {
            var c = rest[i];
            if (c == '_')
            {
                Separate(words);
                continue;
            }
            if (i > 0 && StartsWord(rest, i))
            {
                Separate(words);
            }
            words.Append(words.Length == 0 || words[^1] == ' ' ? char.ToUpperInvariant(c) : c);
        }
        return words.ToString().Trim();
    }

    // a capital after a lower-case letter or digit, or the last capital of a run followed by lower case
    private static bool StartsWord(string s, int i) =>
        char.IsUpper(s[i]) && (char.IsLower(s[i - 1]) || char.IsDigit(s[i - 1]) || (i + 1 < s.Length && char.IsUpper(s[i - 1]) && char.IsLower(s[i + 1])));

    private static void Separate(StringBuilder words)
    {
        if (words.Length > 0 && words[^1] != ' ')
        {
            words.Append(' ');
        }
    }
}
