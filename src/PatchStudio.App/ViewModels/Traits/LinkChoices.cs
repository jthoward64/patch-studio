// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Traits;

/// <summary>Records as the choices of a link, by label.</summary>
internal static class LinkChoices
{
    // a catalog's records are one list for as long as it is kept, so its choices are worked out once
    private static readonly ConditionalWeakTable<IReadOnlyList<RecordSummary>, IReadOnlyList<LinkChoice>> Sorted = [];

    // the merged choices of each first type's choices, kept while every type's are the same lists
    private static readonly ConditionalWeakTable<IReadOnlyList<LinkChoice>, Merged> Kept = [];

    /// <returns>A choice for each record, ordered by label in the current culture, records of the same label in their order; the same list for the same records.</returns>
    public static IReadOnlyList<LinkChoice> Of(IReadOnlyList<RecordSummary> records) =>
        Sorted.GetValue(records, all => [.. all.Select(r => new LinkChoice(r.FormKey, LinkChoice.Of(r))).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)]);

    /// <returns>A choice for each record of any of the types, ordered by label; the same list while the types' records are.</returns>
    public static IReadOnlyList<LinkChoice> Among(ProjectSession session, IReadOnlyList<RecordKind> kinds)
    {
        session.Records.ReadCatalogs(kinds);
        IReadOnlyList<LinkChoice>[] parts = [.. kinds.Select(k => Of(session.Catalog(k).Records))];
        if (parts is [var only])
        {
            return only;
        }
        if (parts.Length == 0)
        {
            return [];
        }
        if (Kept.TryGetValue(parts[0], out var kept) && kept.Parts.SequenceEqual(parts, ReferenceEqualityComparer.Instance))
        {
            return kept.Choices;
        }
        var merged = new Merged(parts, [.. parts.SelectMany(p => p).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)]);
        Kept.AddOrUpdate(parts[0], merged);
        return merged.Choices;
    }

    private sealed record Merged(IReadOnlyList<LinkChoice>[] Parts, IReadOnlyList<LinkChoice> Choices);
}
