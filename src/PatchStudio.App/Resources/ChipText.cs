// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Resources;

/// <summary>What a record list filter chip says.</summary>
internal static class ChipText
{
    /// <returns>Such as "Race: Nord or Imperial", or "Uses Only: Body, Hands" for values taken together; the kind or the values alone when the other is empty.</returns>
    /// <param name="kind">What it narrows by, such as "Race".</param>
    /// <param name="values">Its values.</param>
    /// <param name="join">Puts two of its values together; "or" when null.</param>
    public static string Of(string kind, IReadOnlyList<string> values, CompositeFormat? join = null)
    {
        var shown = values.Where(v => v.Length > 0).ToList();
        var joined = shown.Count == 0 ? "" : shown.Skip(1).Aggregate(shown[0], (all, next) => Formats.Format(join ?? Formats.ChipValuesOr, all, next));
        return Labeled(kind, joined);
    }

    /// <returns>As <see cref="Of"/>, but the first value and how many more there are, such as "Race: Nord +2".</returns>
    public static string Short(string kind, IReadOnlyList<string> values)
    {
        var shown = values.Where(v => v.Length > 0).ToList();
        return Labeled(kind, shown.Count == 0 ? "" : shown.Count == 1 ? shown[0] : Formats.Format(Formats.ChipFirstOf, shown[0], shown.Count - 1));
    }

    private static string Labeled(string kind, string values) => kind.Length == 0 ? values : values.Length == 0 ? kind : Punctuation.Labeled(kind, values);
}
