// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Traits;

/// <summary>Records as the choices of a link, by label.</summary>
internal static class LinkChoices
{
    // a catalog's records are one list for as long as it is kept, so its choices are worked out once
    private static readonly ConditionalWeakTable<IReadOnlyList<RecordSummary>, IReadOnlyList<LinkChoice>> Sorted = [];

    /// <returns>A choice for each record, ordered by label in the current culture, records of the same label in their order; the same list for the same records.</returns>
    public static IReadOnlyList<LinkChoice> Of(IReadOnlyList<RecordSummary> records) =>
        Sorted.GetValue(records, all => [.. all.Select(r => new LinkChoice(r.FormKey, LinkChoice.Of(r))).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)]);
}
