// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Values offered for a filter outside any facet.</summary>
internal static class FilterOffers
{
    /// <returns>The records built from the same meshes as the rows, as they are now; null with none.</returns>
    public static FilterOffer? SameMeshes(IReadOnlyList<RecordRowViewModel> rows, FilterLookups lookups)
    {
        if (new TraitsTarget(rows).Kind is not { } kind)
        {
            return null;
        }
        IReadOnlyList<RecordSummary> records = [.. rows.Select(r => r.Record)];
        var name = rows switch
        {
            [var one] => Formats.Format(Formats.RecordsSameMeshesAs, Named(one)),
            [var first, ..] => Formats.Format(Formats.RecordsSameMeshesAsMany, Named(first), rows.Count - 1),
            _ => "",
        };
        return new FilterOffer(FilterKinds.SameMeshes, name, new object(), new SetTest((s, _) => lookups.SameMeshes(kind, records, s.Textures), s => s.Textures));

        static string? Named(RecordRowViewModel row) => row.Name.Length > 0 ? row.Name : row.EditorId;
    }
}
