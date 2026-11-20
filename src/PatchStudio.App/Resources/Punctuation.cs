// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Resources;

/// <summary>The language's punctuation for a list, a qualifier in brackets and a label before its text.</summary>
internal static class Punctuation
{
    public static string List<T>(IEnumerable<T> items) => string.Join(Strings.ListSeparator, items);

    public static string List(params string[] items) => string.Join(Strings.ListSeparator, items);

    /// <returns>The text with the qualifier in brackets after it.</returns>
    public static string Qualified(object? text, object? qualifier) => Formats.Format(Formats.Qualified, text, qualifier);

    /// <returns>The text after its label.</returns>
    public static string Labeled(object? label, object? text) => Formats.Format(Formats.Labeled, label, text);
}
