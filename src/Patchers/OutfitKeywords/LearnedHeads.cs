// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Which outfit keywords the model learned from tagged outfits decides, and what stays measured beside it.</summary>
internal static partial class LearnedHeads
{
    /// <summary>The model over the outfit keywords' rules.</summary>
    public static LearnedKeywords Of(CoverageModel model) => new(model, Head, (rule, term) => Graded(rule.Keyword) && term.Measure is CoverageTransparency t && t.Name == Regions.Cloth);

    /// <summary>
    /// The model's keyword for an outfit keyword: a men's keyword shares the women's, and an Advanced Nudity Detection
    /// see-through grade its garment's, how see-through being measured. Null for what is measured outright: how much is
    /// covered or bared, and flash risk.
    /// </summary>
    public static string? Head(string keyword)
    {
        if (Measured().IsMatch(keyword))
        {
            return null;
        }
        var womens = keyword == "AND_HimboSkirt" ? "AND_ShowgirlSkirt" : keyword.Replace("_Male", "", StringComparison.Ordinal);
        return Graded(keyword) && Grade().Replace(womens, "") is var garment && CoverageRules.Keywords.Contains(garment) ? garment : womens;
    }

    /// <summary>
    /// The group a keyword is suggested one of: its own exclusive group, with a top and a bra joined, and a bottom and what is
    /// worn beneath it, one piece seldom being both.
    /// </summary>
    /// <param name="keyword">The keyword's editor ID.</param>
    /// <param name="exclusive">Its own exclusive group; null when it has none.</param>
    public static string? SuggestedIn(string keyword, string? exclusive) => (exclusive ?? keyword) switch
    {
        "AND/ArmorTop" or "AND/Bra" => "AND/Top",
        "AND/ArmorTop/Male" or "AND/Bra/Male" => "AND/Top/Male",
        "AND/ArmorBottom" or "AND/Hotpants" or "AND/Thong" or "AND/Underwear" or "AND/CString" => "AND/Bottom",
        "AND/ArmorBottom/Male" or "AND/Hotpants/Male" or "AND/Thong/Male" or "AND/Underwear/Male" or "AND/BananaHammock" => "AND/Bottom/Male",
        "SLA_ArmorPartTop" or "SLA_Brabikini" => "SLA/Top",
        "SLA_ArmorPartBottom" or "SLA/Pants" or "SLA/Panties" => "SLA/Bottom",
        _ => exclusive,
    };

    // Advanced Nudity Detection's garments in their see-through grades, a no-cover form apart, as it is a garment of its own
    private static bool Graded(string keyword) => keyword.StartsWith("AND_", StringComparison.Ordinal) && !keyword.Contains("_NoCover", StringComparison.Ordinal);

    [GeneratedRegex("T(_Low|_High)?$")]
    private static partial Regex Grade();

    [GeneratedRegex("^(AND_(CoversAll|EffectivelyNaked|.*FlashRisk)|(Covered|Exposed)(Genitals|Navel|Nipples|Waist)M?$)")]
    private static partial Regex Measured();
}
