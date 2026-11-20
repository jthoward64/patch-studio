// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Where a keyword sits within its vocabulary.</summary>
/// <param name="Name">The part of the vocabulary it is listed under; null for none.</param>
/// <param name="ExclusiveGroup">The keywords it excludes on one item, as the mod reading them settles on one; null when it excludes none.</param>
internal sealed record OutfitSection(string? Name, string? ExclusiveGroup = null)
{
    public static readonly OutfitSection None = new((string?)null);
}
