// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Sakr;

/// <param name="Sex">Which body the keyword is for.</param>
/// <param name="GroupLabel">The group as the user sees it.</param>
/// <param name="Group">The group; radio keywords of one group exclude each other.</param>
/// <param name="EditorId">The keyword's editor ID, the same in every SAKR version.</param>
/// <param name="Label">The keyword as the user sees it.</param>
/// <param name="Radio">One of its group at most.</param>
internal sealed record SakrKeyword(string Sex, string GroupLabel, string Group, string EditorId, string Label, bool Radio);

/// <summary>SAKR's keywords, from SAKR Tagger's <c>src/keywords.js</c> (Langmans/sakr-tagger 5805bed, MIT).</summary>
internal static class SakrCatalog
{
    public static readonly IReadOnlyList<SakrKeyword> All =
    [
        new("Female", "Top armor", "armorTop", "sakr_kwd_armorTopFull", "Full", true),
        new("Female", "Top armor", "armorTop", "sakr_kwd_armorTopBreast", "Breast", true),
        new("Female", "Top armor", "armorTop", "sakr_kwd_armorTopLewd", "Lewd", true),
        new("Female", "Bottom armor", "armorBottom", "sakr_kwd_armorBottomFull", "Full", true),
        new("Female", "Bottom armor", "armorBottom", "sakr_kwd_armorBottomButt", "Butt", true),
        new("Female", "Bottom armor", "armorBottom", "sakr_kwd_armorBottomLewd", "Lewd", true),
        new("Female", "Panty", "panty", "sakr_kwd_pantyNormal", "Normal", true),
        new("Female", "Panty", "panty", "sakr_kwd_pantyThong", "Thong", true),
        new("Female", "Panty", "panty", "sakr_kwd_pantyGString", "G-String", true),
        new("Female", "Panty", "panty", "sakr_kwd_pantyTagSheer", "Sheer", false),
        new("Female", "Bra", "bra", "sakr_kwd_braNormal", "Normal", true),
        new("Female", "Bra", "bra", "sakr_kwd_braBikini", "Bikini", true),
        new("Female", "Bra", "bra", "sakr_kwd_braMicroBikini", "Micro", true),
        new("Female", "Bra", "bra", "sakr_kwd_braTagSheer", "Sheer", false),
        new("Female", "Pants", "pants", "sakr_kwd_pantsLong", "Long", true),
        new("Female", "Pants", "pants", "sakr_kwd_pantsShorts", "Shorts", true),
        new("Female", "Pants", "pants", "sakr_kwd_pantsHotPants", "Hot Pants", true),
        new("Female", "Pants", "pants", "sakr_kwd_pantsThong", "Thong", true),
        new("Female", "Pants", "pants", "sakr_kwd_pantsTagTight", "Tight", false),
        new("Female", "Pants", "pants", "sakr_kwd_pantsTagSheer", "Sheer", false),
        new("Female", "Skirt", "skirt", "sakr_kwd_skirtLong", "Long", true),
        new("Female", "Skirt", "skirt", "sakr_kwd_skirtShort", "Short", true),
        new("Female", "Skirt", "skirt", "sakr_kwd_skirtMini", "Mini", true),
        new("Female", "Skirt", "skirt", "sakr_kwd_skirtMicro", "Micro", true),
        new("Female", "Skirt", "skirt", "sakr_kwd_skirtTagTight", "Tight", false),
        new("Female", "Skirt", "skirt", "sakr_kwd_skirtTagSheer", "Sheer", false),
        new("Female", "Top", "top", "sakr_kwd_topFull", "Full", true),
        new("Female", "Top", "top", "sakr_kwd_topCleavage", "Cleavage", true),
        new("Female", "Top", "top", "sakr_kwd_topLowCutCleavage", "Low Cut", true),
        new("Female", "Top", "top", "sakr_kwd_topTagTankTop", "Tank Top", false),
        new("Female", "Top", "top", "sakr_kwd_topTagCropTop", "Crop Top", false),
        new("Female", "Top", "top", "sakr_kwd_topTagHalterTop", "Halter Top", false),
        new("Female", "Top", "top", "sakr_kwd_topTagSideBoob", "Side Boob", false),
        new("Female", "Top", "top", "sakr_kwd_topTagTight", "Tight", false),
        new("Female", "Top", "top", "sakr_kwd_topTagSheer", "Sheer", false),
        new("Female", "Stockings", "stockings", "sakr_kwd_stockingsLong", "Long", true),
        new("Female", "Stockings", "stockings", "sakr_kwd_stockingsTagShiny", "Shiny", false),
        new("Female", "Stockings", "stockings", "sakr_kwd_stockingsTagSheer", "Sheer", false),
        new("Female", "Shoes", "shoes", "sakr_kwd_shoesHighHeels", "High Heels", true),
        new("Female", "Shoes", "shoes", "sakr_kwd_shoesKillerHeels", "Killer Heels", true),
        new("Male", "Top armor", "armorTop", "sakr_kwd_armorTopFull_MALE", "Full", true),
        new("Male", "Top armor", "armorTop", "sakr_kwd_armorTopBreast_MALE", "Breast", true),
        new("Male", "Top armor", "armorTop", "sakr_kwd_armorTopLewd_MALE", "Lewd", true),
        new("Male", "Bottom armor", "armorBottom", "sakr_kwd_armorBottomFull_MALE", "Full", true),
        new("Male", "Bottom armor", "armorBottom", "sakr_kwd_armorBottomButt_MALE", "Butt", true),
        new("Male", "Bottom armor", "armorBottom", "sakr_kwd_armorBottomLewd_MALE", "Lewd", true),
        new("Male", "Panty", "panty", "sakr_kwd_pantyNormal_MALE", "Normal", true),
        new("Male", "Panty", "panty", "sakr_kwd_pantyThong_MALE", "Thong", true),
        new("Male", "Panty", "panty", "sakr_kwd_pantyGString_MALE", "G-String", true),
        new("Male", "Panty", "panty", "sakr_kwd_pantyTagSheer_MALE", "Sheer", false),
        new("Male", "Pants", "pants", "sakr_kwd_pantsLong_MALE", "Long", true),
        new("Male", "Pants", "pants", "sakr_kwd_pantsShorts_MALE", "Shorts", true),
        new("Male", "Pants", "pants", "sakr_kwd_pantsHotPants_MALE", "Hot Pants", true),
        new("Male", "Pants", "pants", "sakr_kwd_pantsThong_MALE", "Thong", true),
        new("Male", "Pants", "pants", "sakr_kwd_pantsTagTight_MALE", "Tight", false),
        new("Male", "Pants", "pants", "sakr_kwd_pantsTagSheer_MALE", "Sheer", false),
        new("Male", "Top", "top", "sakr_kwd_topFull_MALE", "Full", true),
        new("Male", "Top", "top", "sakr_kwd_topBreast_MALE", "Breast", true),
        new("Male", "Top", "top", "sakr_kwd_topSmallCoverage_MALE", "Small Coverage", true),
        new("Male", "Top", "top", "sakr_kwd_topTagTankTop_MALE", "Tank Top", false),
        new("Male", "Top", "top", "sakr_kwd_topTagCropTop_MALE", "Crop Top", false),
        new("Male", "Top", "top", "sakr_kwd_topTagHalterTop_MALE", "Halter Top", false),
        new("Male", "Top", "top", "sakr_kwd_topTagFrontTorso_MALE", "Front Torso", false),
        new("Male", "Top", "top", "sakr_kwd_topTagTight_MALE", "Tight", false),
        new("Male", "Top", "top", "sakr_kwd_topTagSheer_MALE", "Sheer", false),
        new("Male", "Stockings", "stockings", "sakr_kwd_stockingsLong_MALE", "Long", true),
        new("Male", "Stockings", "stockings", "sakr_kwd_stockingsTagShiny_MALE", "Shiny", false),
        new("Male", "Stockings", "stockings", "sakr_kwd_stockingsTagSheer_MALE", "Sheer", false),
        new("Male", "Shoes", "shoes", "sakr_kwd_shoesHighHeels_MALE", "High Heels", true),
        new("Male", "Shoes", "shoes", "sakr_kwd_shoesKillerHeels_MALE", "Killer Heels", true),
    ];
}
