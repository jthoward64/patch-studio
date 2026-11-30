// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Where a keyword sits within its vocabulary.</summary>
/// <param name="Name">The part of the vocabulary it is listed under; null for none.</param>
/// <param name="ExclusiveGroup">The keywords it excludes on one item, as the mod reading them settles on one; null when it excludes none.</param>
/// <param name="Rank">Its place within its vocabulary, which otherwise keeps the catalogue's order.</param>
/// <param name="Region">The part of the body the section belongs to, as <see cref="Kit.BodyRegions"/> names it; null for none.</param>
/// <param name="Category">The category it shows under where its vocabulary is split by sex; null for the vocabulary's own.</param>
/// <param name="AlsoUnder">Another category it shows under too, for a keyword serving both sexes; null for none.</param>
internal sealed record OutfitSection(string? Name, string? ExclusiveGroup = null, int Rank = 0, string? Region = null, string? Category = null, string? AlsoUnder = null)
{
    public static readonly OutfitSection None = new((string?)null);
}
