// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>Options as the lines of a settings file.</summary>
internal static class OptionLines
{
    /// <remarks>One that would be read as something else than the option it is, or as several lines, is left out.</remarks>
    public static IEnumerable<string> Of(IEnumerable<KeyValuePair<string, string>> options) =>
        options.Where(o => One(o.Key) && One(o.Value) && !o.Key.Contains('=', StringComparison.Ordinal) && !o.Key.StartsWith('[', StringComparison.Ordinal)).Select(o => $"{o.Key}={o.Value}");

    /// <summary>Whether a text is a single line.</summary>
    public static bool One(string text) => !text.AsSpan().ContainsAny('\r', '\n');
}
