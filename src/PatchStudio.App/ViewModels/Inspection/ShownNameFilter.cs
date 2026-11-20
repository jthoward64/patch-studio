// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Inspection;
using PatchStudio.Core.Inspection.Filters;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Inspection;

/// <summary>Fields whose name as the inspector shows it contains the text.</summary>
internal sealed class ShownNameFilter(string text) : IFieldFilter
{
    public bool Matches(InspectedField field) => FieldNames.Of(field.Name).Contains(text, StringComparison.CurrentCultureIgnoreCase);
}
