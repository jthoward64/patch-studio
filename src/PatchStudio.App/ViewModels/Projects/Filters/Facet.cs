// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What the listed records hold of one kind of filter, and the values on offer for it.</summary>
/// <param name="ByRecord">The keys of the values each record has; a record with none may be left out.</param>
/// <param name="Offers">The values on offer.</param>
internal sealed record Facet(IReadOnlyDictionary<FormKey, IReadOnlySet<object>> ByRecord, IReadOnlyList<FilterOffer> Offers)
{
    public bool Has(FormKey record, object key) => ByRecord.TryGetValue(record, out var keys) && keys.Contains(key);
}
