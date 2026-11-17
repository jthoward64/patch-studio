// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Inspection.Filters;

/// <summary>Fields some plugin after the origin changed.</summary>
public sealed class ChangedFilter : IFieldFilter
{
    public bool Matches(InspectedField field) => field.Changed;
}
