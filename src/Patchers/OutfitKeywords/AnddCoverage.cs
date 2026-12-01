// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>What Advanced Nudity Detection's women's keywords say a piece covers, as Dynamic Feminine Female Modesty Animations, which knows no underwear, takes it.</summary>
internal static partial class AnddCoverage
{
    // see-through grades cover as their garment does
    private static readonly HashSet<string> Tops = [with(StringComparer.Ordinal), "AND_ArmorTop", "AND_Bra", "AND_ChestCurtain"];

    private static readonly HashSet<string> Bottoms =
        [with(StringComparer.Ordinal), "AND_ArmorBottom", "AND_Underwear", "AND_Thong", "AND_BananaHammock", "AND_Hotpants", "AND_Miniskirt", "AND_PelvicCurtain"];

    private static readonly HashSet<string> Bare =
    [
        with(StringComparer.Ordinal), "AND_ArmorTop_NoCover", "AND_Bra_NoCover", "AND_ArmorBottom_NoCover", "AND_Underwear_NoCover", "AND_Thong_NoCover", "AND_CString",
        "AND_Microskirt", "AND_ShowgirlSkirt", "AND_AssCurtain", "AND_NipplePasties", "AND_VaginaPasties",
    ];

    /// <returns>Whether the keywords say the piece covers the top, and the bottom; null when none of them says.</returns>
    /// <param name="keywords">The piece's keywords, by editor ID.</param>
    public static (bool Top, bool Bottom)? Of(IEnumerable<string> keywords)
    {
        HashSet<string> said = [with(StringComparer.Ordinal), .. keywords.Select(k => Grade().Replace(k, ""))];
        if (said.Contains("AND_NearlyNaked") || said.Contains("AND_EffectivelyNaked"))
        {
            return (false, false);
        }
        if (said.Contains("AND_CoversAll"))
        {
            return (true, true);
        }
        var (top, bottom) = (said.Overlaps(Tops), said.Overlaps(Bottoms));
        return top || bottom || said.Overlaps(Bare) ? (top, bottom) : null;
    }

    [GeneratedRegex("T(_Low|_High)?$")]
    private static partial Regex Grade();
}
