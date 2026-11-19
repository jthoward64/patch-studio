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
        new("Female", Strings.GroupTopArmor, "armorTop", "sakr_kwd_armorTopFull", Strings.LabelFull, true),
        new("Female", Strings.GroupTopArmor, "armorTop", "sakr_kwd_armorTopBreast", Strings.LabelBreast, true),
        new("Female", Strings.GroupTopArmor, "armorTop", "sakr_kwd_armorTopLewd", Strings.LabelLewd, true),
        new("Female", Strings.GroupBottomArmor, "armorBottom", "sakr_kwd_armorBottomFull", Strings.LabelFull, true),
        new("Female", Strings.GroupBottomArmor, "armorBottom", "sakr_kwd_armorBottomButt", Strings.LabelButt, true),
        new("Female", Strings.GroupBottomArmor, "armorBottom", "sakr_kwd_armorBottomLewd", Strings.LabelLewd, true),
        new("Female", Strings.GroupPanty, "panty", "sakr_kwd_pantyNormal", Strings.LabelNormal, true),
        new("Female", Strings.GroupPanty, "panty", "sakr_kwd_pantyThong", Strings.LabelThong, true),
        new("Female", Strings.GroupPanty, "panty", "sakr_kwd_pantyGString", Strings.LabelGString, true),
        new("Female", Strings.GroupPanty, "panty", "sakr_kwd_pantyTagSheer", Strings.LabelSheer, false),
        new("Female", Strings.GroupBra, "bra", "sakr_kwd_braNormal", Strings.LabelNormal, true),
        new("Female", Strings.GroupBra, "bra", "sakr_kwd_braBikini", Strings.LabelBikini, true),
        new("Female", Strings.GroupBra, "bra", "sakr_kwd_braMicroBikini", Strings.LabelMicro, true),
        new("Female", Strings.GroupBra, "bra", "sakr_kwd_braTagSheer", Strings.LabelSheer, false),
        new("Female", Strings.GroupPants, "pants", "sakr_kwd_pantsLong", Strings.LabelLong, true),
        new("Female", Strings.GroupPants, "pants", "sakr_kwd_pantsShorts", Strings.LabelShorts, true),
        new("Female", Strings.GroupPants, "pants", "sakr_kwd_pantsHotPants", Strings.LabelHotPants, true),
        new("Female", Strings.GroupPants, "pants", "sakr_kwd_pantsThong", Strings.LabelThong, true),
        new("Female", Strings.GroupPants, "pants", "sakr_kwd_pantsTagTight", Strings.LabelTight, false),
        new("Female", Strings.GroupPants, "pants", "sakr_kwd_pantsTagSheer", Strings.LabelSheer, false),
        new("Female", Strings.GroupSkirt, "skirt", "sakr_kwd_skirtLong", Strings.LabelLong, true),
        new("Female", Strings.GroupSkirt, "skirt", "sakr_kwd_skirtShort", Strings.LabelShort, true),
        new("Female", Strings.GroupSkirt, "skirt", "sakr_kwd_skirtMini", Strings.LabelMini, true),
        new("Female", Strings.GroupSkirt, "skirt", "sakr_kwd_skirtMicro", Strings.LabelMicro, true),
        new("Female", Strings.GroupSkirt, "skirt", "sakr_kwd_skirtTagTight", Strings.LabelTight, false),
        new("Female", Strings.GroupSkirt, "skirt", "sakr_kwd_skirtTagSheer", Strings.LabelSheer, false),
        new("Female", Strings.GroupTop, "top", "sakr_kwd_topFull", Strings.LabelFull, true),
        new("Female", Strings.GroupTop, "top", "sakr_kwd_topCleavage", Strings.LabelCleavage, true),
        new("Female", Strings.GroupTop, "top", "sakr_kwd_topLowCutCleavage", Strings.LabelLowCut, true),
        new("Female", Strings.GroupTop, "top", "sakr_kwd_topTagTankTop", Strings.LabelTankTop, false),
        new("Female", Strings.GroupTop, "top", "sakr_kwd_topTagCropTop", Strings.LabelCropTop, false),
        new("Female", Strings.GroupTop, "top", "sakr_kwd_topTagHalterTop", Strings.LabelHalterTop, false),
        new("Female", Strings.GroupTop, "top", "sakr_kwd_topTagSideBoob", Strings.LabelSideBoob, false),
        new("Female", Strings.GroupTop, "top", "sakr_kwd_topTagTight", Strings.LabelTight, false),
        new("Female", Strings.GroupTop, "top", "sakr_kwd_topTagSheer", Strings.LabelSheer, false),
        new("Female", Strings.GroupStockings, "stockings", "sakr_kwd_stockingsLong", Strings.LabelLong, true),
        new("Female", Strings.GroupStockings, "stockings", "sakr_kwd_stockingsTagShiny", Strings.LabelShiny, false),
        new("Female", Strings.GroupStockings, "stockings", "sakr_kwd_stockingsTagSheer", Strings.LabelSheer, false),
        new("Female", Strings.GroupShoes, "shoes", "sakr_kwd_shoesHighHeels", Strings.LabelHighHeels, true),
        new("Female", Strings.GroupShoes, "shoes", "sakr_kwd_shoesKillerHeels", Strings.LabelKillerHeels, true),
        new("Male", Strings.GroupTopArmor, "armorTop", "sakr_kwd_armorTopFull_MALE", Strings.LabelFull, true),
        new("Male", Strings.GroupTopArmor, "armorTop", "sakr_kwd_armorTopBreast_MALE", Strings.LabelBreast, true),
        new("Male", Strings.GroupTopArmor, "armorTop", "sakr_kwd_armorTopLewd_MALE", Strings.LabelLewd, true),
        new("Male", Strings.GroupBottomArmor, "armorBottom", "sakr_kwd_armorBottomFull_MALE", Strings.LabelFull, true),
        new("Male", Strings.GroupBottomArmor, "armorBottom", "sakr_kwd_armorBottomButt_MALE", Strings.LabelButt, true),
        new("Male", Strings.GroupBottomArmor, "armorBottom", "sakr_kwd_armorBottomLewd_MALE", Strings.LabelLewd, true),
        new("Male", Strings.GroupPanty, "panty", "sakr_kwd_pantyNormal_MALE", Strings.LabelNormal, true),
        new("Male", Strings.GroupPanty, "panty", "sakr_kwd_pantyThong_MALE", Strings.LabelThong, true),
        new("Male", Strings.GroupPanty, "panty", "sakr_kwd_pantyGString_MALE", Strings.LabelGString, true),
        new("Male", Strings.GroupPanty, "panty", "sakr_kwd_pantyTagSheer_MALE", Strings.LabelSheer, false),
        new("Male", Strings.GroupPants, "pants", "sakr_kwd_pantsLong_MALE", Strings.LabelLong, true),
        new("Male", Strings.GroupPants, "pants", "sakr_kwd_pantsShorts_MALE", Strings.LabelShorts, true),
        new("Male", Strings.GroupPants, "pants", "sakr_kwd_pantsHotPants_MALE", Strings.LabelHotPants, true),
        new("Male", Strings.GroupPants, "pants", "sakr_kwd_pantsThong_MALE", Strings.LabelThong, true),
        new("Male", Strings.GroupPants, "pants", "sakr_kwd_pantsTagTight_MALE", Strings.LabelTight, false),
        new("Male", Strings.GroupPants, "pants", "sakr_kwd_pantsTagSheer_MALE", Strings.LabelSheer, false),
        new("Male", Strings.GroupTop, "top", "sakr_kwd_topFull_MALE", Strings.LabelFull, true),
        new("Male", Strings.GroupTop, "top", "sakr_kwd_topBreast_MALE", Strings.LabelBreast, true),
        new("Male", Strings.GroupTop, "top", "sakr_kwd_topSmallCoverage_MALE", Strings.LabelSmallCoverage, true),
        new("Male", Strings.GroupTop, "top", "sakr_kwd_topTagTankTop_MALE", Strings.LabelTankTop, false),
        new("Male", Strings.GroupTop, "top", "sakr_kwd_topTagCropTop_MALE", Strings.LabelCropTop, false),
        new("Male", Strings.GroupTop, "top", "sakr_kwd_topTagHalterTop_MALE", Strings.LabelHalterTop, false),
        new("Male", Strings.GroupTop, "top", "sakr_kwd_topTagFrontTorso_MALE", Strings.LabelFrontTorso, false),
        new("Male", Strings.GroupTop, "top", "sakr_kwd_topTagTight_MALE", Strings.LabelTight, false),
        new("Male", Strings.GroupTop, "top", "sakr_kwd_topTagSheer_MALE", Strings.LabelSheer, false),
        new("Male", Strings.GroupStockings, "stockings", "sakr_kwd_stockingsLong_MALE", Strings.LabelLong, true),
        new("Male", Strings.GroupStockings, "stockings", "sakr_kwd_stockingsTagShiny_MALE", Strings.LabelShiny, false),
        new("Male", Strings.GroupStockings, "stockings", "sakr_kwd_stockingsTagSheer_MALE", Strings.LabelSheer, false),
        new("Male", Strings.GroupShoes, "shoes", "sakr_kwd_shoesHighHeels_MALE", Strings.LabelHighHeels, true),
        new("Male", Strings.GroupShoes, "shoes", "sakr_kwd_shoesKillerHeels_MALE", Strings.LabelKillerHeels, true),
    ];
}
