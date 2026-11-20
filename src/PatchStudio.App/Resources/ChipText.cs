// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Resources;

/// <summary>What a record list filter chip says.</summary>
internal static class ChipText
{
    /// <returns>Such as "Race: Nord or Imperial"; the kind or the values alone when the other is empty.</returns>
    /// <param name="kind">What it narrows by, such as "Race".</param>
    /// <param name="values">The values it takes any of.</param>
    public static string Of(string kind, IReadOnlyList<string> values)
    {
        var shown = values.Where(v => v.Length > 0).ToList();
        var joined = shown.Count == 0 ? "" : shown.Skip(1).Aggregate(shown[0], (all, next) => Formats.Format(Formats.ChipValuesOr, all, next));
        return kind.Length == 0 ? joined : joined.Length == 0 ? kind : Formats.Format(Formats.ChipKindValues, kind, joined);
    }
}
