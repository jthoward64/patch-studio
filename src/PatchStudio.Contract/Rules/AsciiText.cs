// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Contract.Rules;

/// <summary>Text comparison as C compares bytes: case folded for A to Z only.</summary>
public static class AsciiText
{
    /// <summary>A to Z lowered, as C's <c>tolower</c> lowers bytes; other characters kept.</summary>
    public static string Lower(string text) => string.Create(text.Length, text, (span, source) =>
    {
        for (var i = 0; i < source.Length; i++)
        {
            span[i] = source[i] is >= 'A' and <= 'Z' ? (char)(source[i] + 32) : source[i];
        }
    });

    internal static bool Equal(string text, string other, TextCase textCase) =>
        textCase == TextCase.Exact ? string.Equals(text, other, StringComparison.Ordinal)
        : Ascii.IsValid(text) && Ascii.IsValid(other) ? string.Equals(text, other, StringComparison.OrdinalIgnoreCase)
        : text.Length == other.Length && Compare(text, 0, other, textCase);

    // for ASCII text the runtime's case-insensitive search folds exactly A to Z
    internal static bool Contains(string text, string part, TextCase textCase)
    {
        if (textCase == TextCase.Exact)
        {
            return text.Contains(part, StringComparison.Ordinal);
        }
        if (Ascii.IsValid(text) && Ascii.IsValid(part))
        {
            return text.Contains(part, StringComparison.OrdinalIgnoreCase);
        }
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
