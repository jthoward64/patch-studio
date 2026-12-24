// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Resources;

/// <summary>Text of a project's shown for the user to judge.</summary>
internal static class PlainText
{
    // a project can hold characters that reorder or hide the others
    /// <returns>The text with every character that is not seen as itself replaced by one that is.</returns>
    public static string Of(string text) => string.Concat(text.Select(c =>
        char.GetUnicodeCategory(c) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator ? '\uFFFD' : c));
}
