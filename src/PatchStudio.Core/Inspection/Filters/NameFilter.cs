// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Inspection.Filters;

/// <summary>Fields whose name contains the text, in any case.</summary>
public sealed class NameFilter(string text) : IFieldFilter
{
    public bool Matches(InspectedField field) => field.Name.Contains(text, StringComparison.OrdinalIgnoreCase);
}
