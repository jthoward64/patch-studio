// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>The values each row holds for a filter, equal to another holding the same, whatever list the rows came in.</summary>
/// <param name="held">The values, by record.</param>
internal sealed class RowValues(IReadOnlyDictionary<FormKey, IReadOnlySet<object>> held) : IEquatable<RowValues>
{
    public IReadOnlyDictionary<FormKey, IReadOnlySet<object>> Held => held;

    public bool Equals(RowValues? other) =>
        other is not null && other.Held.Count == held.Count && held.All(h => other.Held.TryGetValue(h.Key, out var values) && ValueSets.Comparer.Equals(values, h.Value));

    public override bool Equals(object? obj) => Equals(obj as RowValues);

    public override int GetHashCode() => held.Count;
}
