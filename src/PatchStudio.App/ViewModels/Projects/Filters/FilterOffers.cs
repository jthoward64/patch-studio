// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Values offered for a filter outside any facet.</summary>
internal static class FilterOffers
{
    /// <returns>The records built from the same meshes as the rows, as they are now; null with none.</returns>
    public static RecordOffer? SameMeshes(IReadOnlyList<RecordRowViewModel> rows, FilterLookups lookups)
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
    public static RecordOffer SameMeshes(RecordKind kind, IReadOnlyList<RecordSummary> records, string name, FilterLookups lookups) =>
        new(FilterKinds.SameMeshes, name, string.Join(' ', records.Select(r => r.FormKey)), new SetTest((s, _) => lookups.SameMeshes(kind, records, s.Textures), s => s.Textures));

    /// <returns>A saved same-meshes value made again from the listed records; null when any of them is not listed.</returns>
    public static RecordOffer? SameMeshes(SavedValue saved, RecordCatalog listed, FilterLookups lookups)
    {
        var keys = saved.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List<RecordSummary> records = [.. keys.Select(k => FormKey.TryFactory(k, out var key) ? listed.Find(key) : null).OfType<RecordSummary>()];
        return records.Count == keys.Length && records.Select(listed.KindOf).Distinct().ToList() is [var kind] ? SameMeshes(kind, records, saved.Name, lookups) : null;
    }

    /// <returns>The armors of the rows' sets, with the parts of the body each set has no piece for as its tip; null when the rows are not armors.</returns>
    public static async Task<RecordOffer?> SameSetAsync(IReadOnlyList<RecordRowViewModel> rows, FilterLookups lookups)
    {
        if (new TraitsTarget(rows).Kind is not { Name: "Armor" } || rows is not [var first, ..])
        {
            return null;
        }
        var name = rows.Count == 1
            ? Formats.Format(Formats.RecordsSameSetOf, Named(first.Record))
            : Formats.Format(Formats.RecordsSameSetOfMany, Named(first.Record), rows.Count - 1);
        return await SameSetAsync([.. rows.Select(r => r.Record)], name, lookups).ConfigureAwait(false);
    }

    /// <returns>The armors of these armors' sets, keyed by their form keys so a saved filter can make it again.</returns>
    public static async Task<RecordOffer> SameSetAsync(IReadOnlyList<RecordSummary> armors, string name, FilterLookups lookups)
    {
        var sets = await lookups.SameSet(armors).ConfigureAwait(false);
        IReadOnlySet<FormKey> pieces = sets.SelectMany(s => s.Pieces).ToHashSet();
        return new(FilterKinds.SameSet, name, string.Join(' ', armors.Select(a => a.FormKey)), new SetTest((_, _) => Task.FromResult(pieces), _ => true), Bare(sets, armors));
    }

    /// <returns>A saved same-set value made again from the listed armors; null when any of them is not listed.</returns>
    public static async Task<RecordOffer?> SameSetAsync(SavedValue saved, RecordCatalog listed, FilterLookups lookups)
    {
        var keys = saved.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List<RecordSummary> armors = [.. keys.Select(k => FormKey.TryFactory(k, out var key) ? listed.Find(key) : null).OfType<RecordSummary>()];
        return armors.Count == keys.Length && armors.Count > 0 ? await SameSetAsync(armors, saved.Name, lookups).ConfigureAwait(false) : null;
    }

    // the parts of the body each set has no piece for, by the armor asked about when there are several sets
    private static string? Bare(IReadOnlyList<ArmorSet> sets, IReadOnlyList<RecordSummary> armors)
    {
        var byKey = armors.ToDictionary(a => a.FormKey);
        List<ArmorSet> distinct = [];
        foreach (var set in sets.Where(s => !distinct.Any(d => d.Pieces.SetEquals(s.Pieces))))
        {
            distinct.Add(set);
        }
        List<string> lines =
        [
            .. distinct.Where(s => s.Missing.Count > 0).Select(s => distinct.Count == 1
                ? Formats.Format(Formats.RecordsSameSetBare, Punctuation.List(s.Missing.Select(SlotNames.Group)))
                : Formats.Format(Formats.RecordsSameSetBareOf, Named(byKey[s.Armor]), Punctuation.List(s.Missing.Select(SlotNames.Group)))),
        ];
        return lines.Count > 0 ? string.Join('\n', lines) : null;
    }

    private static string? Named(RecordSummary record) => !string.IsNullOrEmpty(record.Name) ? record.Name : record.EditorId;

    /// <returns>The records the layer's Edits reach, found again after each change to the project.</returns>
    public static RecordOffer Layer(string id, string name, FilterLookups lookups) =>
        new(FilterKinds.Layer, name, id, new SetTest((_, _) => lookups.Layer(id), s => s.Changes));
}
