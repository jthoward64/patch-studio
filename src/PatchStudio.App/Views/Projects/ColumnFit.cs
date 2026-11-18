// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Views.Projects;

/// <summary>Which of a table's columns fit its width, dropping the least wanted first.</summary>
internal static class ColumnFit
{
    /// <param name="byPriority">Each column's ID and least width, most wanted first; the first always fits.</param>
    /// <param name="width">The width to fit; every column fits when it is not yet known.</param>
    public static IReadOnlySet<string> Fitting(IEnumerable<(string Id, double Least)> byPriority, double width)
    {
        var fitting = new HashSet<string>(StringComparer.Ordinal);
        var used = 0.0;
        foreach (var (id, least) in byPriority)
        {
            if (fitting.Count > 0 && width > 0 && used + least > width)
            {
                break;
            }
            fitting.Add(id);
            used += least;
        }
        return fitting;
    }
}
