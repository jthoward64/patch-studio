// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>Complex Sorter's operators on an element's text, as <c>DynamicPatcher</c> applies them.</summary>
internal static class CsCompare
{
    /// <summary>The operators that test a list of names, such as keywords, for any of the values.</summary>
    public static bool Lists(string op) => op is "equals" or "contains" or "beginsWith" or "endsWith";

    public static bool Texts(string op) => Lists(op) || op is "numEquals" or "greaterThan" or "lessThan";

    /// <summary>
    /// <c>equals</c> any value ignoring case; <c>contains</c> one ignoring case; <c>beginsWith</c> and <c>endsWith</c> one in case; the numeric ones
    /// against the first value, empty text being 0. An empty value contains, begins and ends nothing, as Delphi's <c>Pos</c> finds it nowhere.
    /// </summary>
    public static bool Test(string op, IReadOnlyList<string> values, string text) => op switch
    {
        "equals" => values.Contains(text, StringComparer.OrdinalIgnoreCase),
        "contains" => values.Any(v => v.Length > 0 && text.Contains(v, StringComparison.OrdinalIgnoreCase)),
        "beginsWith" => values.Any(v => v.Length > 0 && text.StartsWith(v, StringComparison.Ordinal)),
        "endsWith" => values.Any(v => v.Length > 0 && text.EndsWith(v, StringComparison.Ordinal)),
        "numEquals" => Number(text) is { } n && Number(First(values)) is { } m && n == m,
        "greaterThan" => Number(text) is { } n && Number(First(values)) is { } m && n > m,
        _ => Number(text) is { } n && Number(First(values)) is { } m && n < m,
    };

    private static string First(IReadOnlyList<string> values) => values is [var first, ..] ? first : "";

    private static double? Number(string text) =>
        text.Length == 0 ? 0 : double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;
}
