// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Resources;

/// <summary>Numbers as the user types them.</summary>
internal static class NumberText
{
    /// <returns>The number typed, as the user's culture writes one; null when it is not a number.</returns>
    public static double? Read(string? text) => double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value) ? value : null;

    /// <returns>The number typed for a field.</returns>
    /// <exception cref="FormatException">The text is not a number; the message names the field.</exception>
    public static double Read(string text, RecordField field) => Read(text, RecordLabels.Field(field));

    /// <returns>The number typed for what the label names.</returns>
    /// <exception cref="FormatException">The text is not a number; the message names it.</exception>
    public static double Read(string text, string label) => Read(text) ?? throw new FormatException(Formats.Format(Formats.EditInvalidNumber, label));
}
