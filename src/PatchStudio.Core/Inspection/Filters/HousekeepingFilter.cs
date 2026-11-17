// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Inspection.Filters;

/// <summary>A record header's bookkeeping fields, which nearly every plugin changes.</summary>
public sealed class HousekeepingFilter : IFieldFilter
{
    private static readonly HashSet<string> Names = ["MajorRecordFlagsRaw", "VersionControl", "FormVersion", "Version2"];

    public bool Matches(InspectedField field) => Names.Contains(field.Name);
}
