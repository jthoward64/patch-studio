// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Outfit keywords that follow from what an armor covers, across the vocabularies the catalogue holds. First guesses, to be tuned against real outfits.</summary>
/// <remarks>Modesty Toggle's keywords are left out: lists give them for where animations play, not for what a piece covers.</remarks>
internal static class CoverageRules
{
    public static IReadOnlyList<CoverageRule> All { get; } = [.. AndRules.All, .. SlaRules.All, .. OrfRules.All, .. CaekdRules.All];

    private static readonly Lazy<CoverageModel?> LearnedModel = new(() => CoverageModel.Embedded(typeof(CoverageRules).Assembly, "CoverageModel.json.gz"));

    /// <summary>Trees learned from curated outfits deciding the keywords they beat the rules on, for women.</summary>
    public static CoverageModel? Model => LearnedModel.Value;

    /// <summary>The keywords the rules measure.</summary>
    public static IReadOnlySet<string> Keywords { get; } = All.Select(r => r.Keyword).ToHashSet(StringComparer.Ordinal);
}
