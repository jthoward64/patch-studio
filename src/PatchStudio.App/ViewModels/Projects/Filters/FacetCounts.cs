// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

internal static class FacetCounts
{
    /// <returns>How many of the rows' records have or may have each value of each facet.</returns>
    /// <param name="rows">The rows, a record each.</param>
    /// <param name="facets">What the records hold, by kind.</param>
    /// <param name="chips">Each chip's kind, whether it needs all of its values, and its test.</param>
    public static IReadOnlyDictionary<(FilterKind Kind, object Key), FacetCount> Of(
        IReadOnlyList<RecordRowViewModel> rows, IReadOnlyDictionary<FilterKind, Facet> facets, IReadOnlyList<(FilterKind Kind, bool NeedsAll, Func<RecordRowViewModel, bool?> Test)> chips)
    {
        var counts = new Dictionary<(FilterKind, object), FacetCount>();
        foreach (var row in rows)
        {
            // the one kind whose chips alone the row fails, if any; a row failing two kinds counts for none
            FilterKind? failing = null;
            var (counted, left) = (true, true);
            foreach (var (kind, needsAll, test) in chips)
            {
                if (test(row) == false)
                {
                    counted = failing is null || failing == kind;
                    failing = kind;
                    left &= !needsAll;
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
                if (failing is null || failing == kind)
                {
                    foreach (var key in facet.Of(row.Record.FormKey))
                    {
                        counts[(kind, key)] = counts.GetValueOrDefault((kind, key)).Plus(1, left);
                    }
                }
            }
        }
        return counts;
    }
}
