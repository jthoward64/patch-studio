// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

internal static class FacetCounts
{
    /// <returns>How many of the rows' records have each value of each facet, a record counted for a kind's values only when every chip of the other kinds passes it.</returns>
    /// <param name="rows">The rows, a record each.</param>
    /// <param name="facets">What the records hold, by kind.</param>
    /// <param name="chips">Each chip's kind and test.</param>
    public static IReadOnlyDictionary<(FilterKind Kind, object Key), int> Of(
        IReadOnlyList<RecordRowViewModel> rows, IReadOnlyDictionary<FilterKind, Facet> facets, IReadOnlyList<(FilterKind Kind, Func<RecordRowViewModel, bool> Test)> chips)
    {
        var counts = new Dictionary<(FilterKind, object), int>();
        foreach (var row in rows)
        {
            // the one kind whose chips alone the row fails, if any; a row failing two kinds counts for none
            FilterKind? failing = null;
            var counted = true;
            foreach (var (kind, test) in chips)
            {
                if (!test(row))
                {
                    counted = failing is null || failing == kind;
                    failing = kind;
                    if (!counted)
                    {
                        break;
                    }
                }
            }
            if (!counted)
            {
                continue;
            }
            foreach (var (kind, facet) in facets)
            {
                if ((failing is null || failing == kind) && facet.ByRecord.TryGetValue(row.Record.FormKey, out var keys))
                {
                    foreach (var key in keys)
                    {
                        counts[(kind, key)] = counts.GetValueOrDefault((kind, key)) + 1;
                    }
                }
            }
        }
        return counts;
    }
}
