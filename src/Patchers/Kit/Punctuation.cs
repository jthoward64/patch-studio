// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>The language's punctuation for a list and a qualifier in brackets, for text patchers show.</summary>
public static class Punctuation
{
    public static string List<T>(IEnumerable<T> items) => string.Join(Strings.ListSeparator, items);

    public static string List(params string[] items) => string.Join(Strings.ListSeparator, items);

    /// <returns>The text with the qualifier in brackets after it.</returns>
    public static string Qualified(string text, string qualifier) => Strings.FormatQualified(text, qualifier);
}
