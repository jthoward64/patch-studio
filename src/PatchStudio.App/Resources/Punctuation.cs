// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Resources;

/// <summary>The language's punctuation for a list, a qualifier in brackets and a label before its text, and a place in a file.</summary>
internal static class Punctuation
{
    public static string List<T>(IEnumerable<T> items) => string.Join(Strings.ListSeparator, items);

    public static string List(params string[] items) => string.Join(Strings.ListSeparator, items);

    /// <returns>The words with a capital first letter, to stand on their own.</returns>
    public static string Sentence(string words) => words.Length == 0 ? words : char.ToUpper(words[0], CultureInfo.CurrentCulture) + words[1..];

    /// <returns>The text with the qualifier in brackets after it.</returns>
    public static string Qualified(object? text, object? qualifier) => Formats.Format(Formats.Qualified, text, qualifier);

    /// <returns>The text after its label.</returns>
    public static string Labeled(object? label, object? text) => Formats.Format(Formats.Labeled, label, text);

    /// <summary>A place in a file as compilers and editors write it, the same in every language; the file alone when the line is not known.</summary>
    public static string Located(string path, int line, int column) =>
        line < 1 ? path : string.Create(CultureInfo.InvariantCulture, $"{path}:{line}:{column}");
}
