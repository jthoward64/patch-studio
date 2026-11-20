// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Records;

/// <summary>The types of record a project can create: those a patch fills or points records at, not those that make a mod.</summary>
public static class CreatableKinds
{
    public static readonly IReadOnlySet<string> Names = new HashSet<string>(StringComparer.Ordinal) { "Location", "Outfit", "LeveledItem", "Keyword", "FormList" };
}
