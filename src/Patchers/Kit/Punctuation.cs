// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>The language's punctuation for a list and a qualifier in brackets, for text patchers show.</summary>
public static class Punctuation
{
    public static string List<T>(IEnumerable<T> items) => string.Join(Strings.ListSeparator, items);

    public static string List(params string[] items) => string.Join(Strings.ListSeparator, items);

    /// <returns>The first <paramref name="shown"/> items as a list, then how many more there are.</returns>
    public static string Shortened<T>(IReadOnlyCollection<T> items, int shown) =>
        items.Count <= shown ? List(items) : Strings.FormatListShortened(List(items.Take(shown)), items.Count - shown);

    /// <returns>The text with the qualifier in brackets after it.</returns>
    public static string Qualified(string text, string qualifier) => Strings.FormatQualified(text, qualifier);
}
