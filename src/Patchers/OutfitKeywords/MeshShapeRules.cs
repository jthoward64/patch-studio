// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Outfit keywords that follow from what an armor covers, across the vocabularies the catalogue holds. First guesses, to be tuned against real outfits.</summary>
/// <remarks>
/// Modesty Toggle's keywords are left out: lists give them for where animations play, not for what a piece covers. So are
/// Outfit Recognition Framework's, which follow from the others' by their links.
/// </remarks>
internal static class MeshShapeRules
{
    public static IReadOnlyList<MeshShapeRule> All { get; } = [.. AndRules.All, .. SlaRules.All, .. CaekdRules.All];

    /// <summary>The keywords the rules measure.</summary>
    public static IReadOnlySet<string> Keywords { get; } = All.Select(r => r.Keyword).ToHashSet(StringComparer.Ordinal);
}
