// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What the listed records hold of one kind of filter, and the values on offer for it.</summary>
/// <param name="ByRecord">The keys of the values each record has; a record with none may be left out.</param>
/// <param name="Offers">The values on offer.</param>
/// <param name="Possible">The keys of the values each record has only if a roll the game makes comes out right; null when none has any.</param>
internal sealed record Facet(
    IReadOnlyDictionary<FormKey, IReadOnlySet<object>> ByRecord, IReadOnlyList<FilterOffer> Offers, IReadOnlyDictionary<FormKey, IReadOnlySet<object>>? Possible = null)
{
    /// <returns>Null when only possible.</returns>
    public bool? Has(FormKey record, object key) => Holds(ByRecord, record, key) ? true : Possible is { } possible && Holds(possible, record, key) ? null : false;

    /// <returns>The keys of the values the record has or may have.</returns>
    public IEnumerable<object> Of(FormKey record) =>
        [.. ByRecord.GetValueOrDefault(record) ?? Enumerable.Empty<object>(), .. Possible?.GetValueOrDefault(record) ?? Enumerable.Empty<object>()];

    private static bool Holds(IReadOnlyDictionary<FormKey, IReadOnlySet<object>> held, FormKey record, object key) => held.TryGetValue(record, out var keys) && keys.Contains(key);
}
