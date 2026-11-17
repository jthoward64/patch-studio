// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Inspection.Filters;

public static class FieldFilters
{
    /// <returns>The fields that match or hold a match; a field that matches keeps all its own fields.</returns>
    public static IReadOnlyList<InspectedField> Apply(IReadOnlyList<InspectedField> fields, IFieldFilter filter) =>
        [.. fields.Select(f => Keep(f, filter)).OfType<InspectedField>()];

    private static InspectedField? Keep(InspectedField field, IFieldFilter filter)
    {
        if (filter.Matches(field))
        {
            return field;
        }
        var children = Apply(field.Children, filter);
        return children.Count > 0 ? field with { Children = children } : null;
    }
}
