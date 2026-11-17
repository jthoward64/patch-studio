// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Outfit keywords that follow from what an armor covers, across the vocabularies the catalogue holds. First guesses, to be tuned against real outfits.</summary>
internal static class CoverageRules
{
    public static IReadOnlyList<CoverageRule> All { get; } = [.. AndRules.All, .. SlaRules.All, .. OrfRules.All, .. ModestyRules.All, .. CaekdRules.All];
}
