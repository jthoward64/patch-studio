// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Inspection.Filters;

/// <summary>Fields with a value, in any plugin, that contains the text, in any case.</summary>
public sealed class ValueFilter(string text) : IFieldFilter
{
    public bool Matches(InspectedField field) => field.Values.Any(v => v?.Contains(text, StringComparison.OrdinalIgnoreCase) == true);
}
