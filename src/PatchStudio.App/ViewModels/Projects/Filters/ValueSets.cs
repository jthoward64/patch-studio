// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Sets of filter values compared by what they hold.</summary>
internal sealed class ValueSets : IEqualityComparer<IReadOnlySet<object>>
{
    public static ValueSets Comparer { get; } = new();

    public bool Equals(IReadOnlySet<object>? x, IReadOnlySet<object>? y) => ReferenceEquals(x, y) || (x is not null && y is not null && x.Count == y.Count && x.SetEquals(y));

    public int GetHashCode(IReadOnlySet<object> obj) => obj.Aggregate(obj.Count, (hash, value) => hash ^ value.GetHashCode());
}
