// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Inspection.Filters;

/// <summary>Fields the filter does not match.</summary>
public sealed class NotFilter(IFieldFilter filter) : IFieldFilter
{
    public bool Matches(InspectedField field) => !filter.Matches(field);
}
