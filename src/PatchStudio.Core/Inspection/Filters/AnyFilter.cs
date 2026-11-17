// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Inspection.Filters;

/// <summary>Fields at least one of the filters matches.</summary>
public sealed class AnyFilter(IEnumerable<IFieldFilter> filters) : IFieldFilter
{
    private readonly IReadOnlyList<IFieldFilter> _filters = [.. filters];

    public bool Matches(InspectedField field) => _filters.Any(f => f.Matches(field));
}
