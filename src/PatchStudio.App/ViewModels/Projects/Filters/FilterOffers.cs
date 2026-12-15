// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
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
        var name = rows switch
        {
            [var one] => Formats.Format(Formats.RecordsSameMeshesAs, Named(one)),
            [var first, ..] => Formats.Format(Formats.RecordsSameMeshesAsMany, Named(first), rows.Count - 1),
            _ => "",
        };
        return SameMeshes(kind, [.. rows.Select(r => r.Record)], name, lookups);

        static string? Named(RecordRowViewModel row) => row.Name.Length > 0 ? row.Name : row.EditorId;
    }

    /// <returns>The records built from the same meshes as these, keyed by their form keys so a saved filter can make it again.</returns>
    public static FilterOffer SameMeshes(RecordKind kind, IReadOnlyList<RecordSummary> records, string name, FilterLookups lookups) =>
        new(FilterKinds.SameMeshes, name, string.Join(' ', records.Select(r => r.FormKey)), new SetTest((s, _) => lookups.SameMeshes(kind, records, s.Textures), s => s.Textures));

    /// <returns>A saved same-meshes value made again from the listed records; null when any of them is not listed.</returns>
    public static FilterOffer? SameMeshes(SavedValue saved, RecordCatalog listed, FilterLookups lookups)
    {
        var keys = saved.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List<RecordSummary> records = [.. keys.Select(k => FormKey.TryFactory(k, out var key) ? listed.Find(key) : null).OfType<RecordSummary>()];
        return records.Count == keys.Length && records.Select(listed.KindOf).Distinct().ToList() is [var kind] ? SameMeshes(kind, records, saved.Name, lookups) : null;
    }

    /// <returns>The records the layer's Edits reach, found again after each change to the project.</returns>
    public static FilterOffer Layer(string id, string name, FilterLookups lookups) =>
        new(FilterKinds.Layer, name, id, new SetTest((_, _) => lookups.Layer(id), s => s.Changes));
}
