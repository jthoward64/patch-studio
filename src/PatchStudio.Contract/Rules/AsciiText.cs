// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Rules;

/// <summary>Text comparison as C compares bytes: case folded for A to Z only.</summary>
internal static class AsciiText
{
    public static bool Equal(string text, string other, TextCase textCase) =>
        text.Length == other.Length && Compare(text, 0, other, textCase);

    public static bool Contains(string text, string part, TextCase textCase)
    {
        for (var start = 0; start + part.Length <= text.Length; start++)
        {
            if (Compare(text, start, part, textCase))
            {
                return true;
            }
        }
        return false;
    }

    private static bool Compare(string text, int start, string part, TextCase textCase)
    {
        for (var i = 0; i < part.Length; i++)
        {
            if (Fold(text[start + i], textCase) != Fold(part[i], textCase))
            {
                return false;
            }
        }
        return true;
    }

    private static char Fold(char c, TextCase textCase) => textCase == TextCase.AsciiInsensitive && c is >= 'A' and <= 'Z' ? (char)(c + 32) : c;
}
