// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>Keywords offered as Traits by editor ID: those starting with a prefix, or an explicit list.</summary>
/// <param name="Category">Groups the Traits in the UI.</param>
/// <param name="Prefix">Editor IDs start with it; it is left out of display names.</param>
/// <param name="RecordTypes">Record types the Traits apply to.</param>
/// <param name="ExclusiveGroup">A record takes one keyword of the family; applying one removes the others.</param>
/// <param name="Only">The family's editor IDs, when not every one with the prefix.</param>
public sealed record KeywordFamily(
    string Category, string Prefix, IReadOnlySet<string> RecordTypes, string? ExclusiveGroup = null, IReadOnlySet<string>? Only = null)
{
    public bool Contains(string editorId) =>
        editorId.StartsWith(Prefix, StringComparison.Ordinal) && editorId.Length > Prefix.Length && (Only?.Contains(editorId) ?? true);
}
