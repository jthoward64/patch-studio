// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Resources;

/// <summary>What a record list filter chip says.</summary>
internal static class ChipText
{
    /// <returns>Such as "Race: Nord or Imperial", or "Uses Only: Body, Hands" for values taken together; the kind or the values alone when the other is empty.</returns>
    /// <param name="kind">What it narrows by, such as "Race".</param>
    /// <param name="values">Its values.</param>
    /// <param name="together">Whether it takes its values together rather than any of them.</param>
    public static string Of(string kind, IReadOnlyList<string> values, bool together = false)
    {
        var shown = values.Where(v => v.Length > 0).ToList();
        var join = together ? Formats.ChipValuesAnd : Formats.ChipValuesOr;
        var joined = shown.Count == 0 ? "" : shown.Skip(1).Aggregate(shown[0], (all, next) => Formats.Format(join, all, next));
        return kind.Length == 0 ? joined : joined.Length == 0 ? kind : Formats.Format(Formats.ChipKindValues, kind, joined);
    }
}
