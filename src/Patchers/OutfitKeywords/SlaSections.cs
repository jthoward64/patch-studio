// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>SexLab Aroused's keywords by what they describe.</summary>
internal static class SlaSections
{
    private static readonly Dictionary<string, Func<string>> Sections = new(StringComparer.Ordinal)
    {
        ["EroticArmor"] = () => Strings.SectionBodyOutfit,
        ["SLA_ArmorPretty"] = () => Strings.SectionBodyOutfit,
        ["SLA_ArmorHalfNaked"] = () => Strings.SectionBodyOutfit,
        ["SLA_ArmorHalfNakedBikini"] = () => Strings.SectionBodyOutfit,
        ["SLA_ArmorLewdLeotard"] = () => Strings.SectionBodyOutfit,
        ["SLA_ArmorSpendex"] = () => Strings.SectionBodyOutfit,
        ["SLA_ArmorTransparent"] = () => Strings.SectionBodyOutfit,
        ["SLA_ArmorCurtain"] = () => Strings.SectionBodyOutfit,
        ["SLA_ArmorPartTop"] = () => Strings.SectionParts,
        ["SLA_ArmorPartBottom"] = () => Strings.SectionParts,
        ["SLA_ArmorFemaleOnly"] = () => Strings.SectionParts,
        ["SLA_HasSleeves"] = () => Strings.SectionParts,
        ["SLA_Brabikini"] = () => Strings.SectionChest,
        ["SLA_PastiesNipple"] = () => Strings.SectionChest,
        ["SLA_PantsNormal"] = () => Strings.SectionBottom,
        ["SLA_MicroHotpants"] = () => Strings.SectionBottom,
        ["SLA_PelvicCurtain"] = () => Strings.SectionBottom,
        ["SLA_FullSkirt"] = () => Strings.SectionSkirt,
        ["SLA_MiniSkirt"] = () => Strings.SectionSkirt,
        ["SLA_MicroSkirt"] = () => Strings.SectionSkirt,
        ["SLA_ShowgirlSkirt"] = () => Strings.SectionSkirt,
        ["SLA_PantiesNormal"] = () => Strings.SectionPanties,
        ["SLA_ThongT"] = () => Strings.SectionPanties,
        ["SLA_ThongLowleg"] = () => Strings.SectionPanties,
        ["SLA_ThongGstring"] = () => Strings.SectionPanties,
        ["SLA_ThongCString"] = () => Strings.SectionPanties,
        ["SLA_PastiesCrotch"] = () => Strings.SectionPanties,
        ["SLA_HasLeggings"] = () => Strings.SectionLegs,
        ["SLA_HasStockings"] = () => Strings.SectionLegs,
        ["SLA_BootsHeels"] = () => Strings.SectionShoes,
        ["SLA_KillerHeels"] = () => Strings.SectionShoes,
        ["SLA_ArmorCapeFull"] = () => Strings.SectionCape,
        ["SLA_ArmorCapeMini"] = () => Strings.SectionCape,
        ["SLA_Earrings"] = () => Strings.SectionJewelry,
        ["SLA_PiercingNose"] = () => Strings.SectionJewelry,
        ["SLA_PiercingLips"] = () => Strings.SectionJewelry,
        ["SLA_PiercingNipple"] = () => Strings.SectionJewelry,
        ["SLA_PiercingBelly"] = () => Strings.SectionJewelry,
        ["SLA_PiercingVulva"] = () => Strings.SectionJewelry,
        ["SLA_PiercingClit"] = () => Strings.SectionJewelry,
        ["SLA_AnalPlug"] = () => Strings.SectionToys,
        ["SLA_AnalPlugTail"] = () => Strings.SectionToys,
        ["SLA_AnalPlugBeads"] = () => Strings.SectionToys,
        ["SLA_VaginalBeads"] = () => Strings.SectionToys,
        ["SLA_VaginalDildo"] = () => Strings.SectionToys,
    };

    public static string Of(string editorId) => Sections.TryGetValue(editorId, out var section) ? section() : Strings.SectionOther;
}
