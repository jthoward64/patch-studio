// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>SexLab Aroused's keywords by what they describe; one garment has one length, cut or heel, so those exclude each other.</summary>
internal static class SlaSections
{
    // in the order they show
    private static readonly Entry[] Entries =
    [
        new("EroticArmor", () => Strings.SectionBodyOutfit),
        new("SLA_ArmorPretty", () => Strings.SectionBodyOutfit),
        new("SLA_ArmorHalfNaked", () => Strings.SectionBodyOutfit),
        new("SLA_ArmorHalfNakedBikini", () => Strings.SectionBodyOutfit),
        new("SLA_ArmorLewdLeotard", () => Strings.SectionBodyOutfit),
        new("SLA_ArmorSpendex", () => Strings.SectionBodyOutfit),
        new("SLA_ArmorTransparent", () => Strings.SectionBodyOutfit),
        new("SLA_ArmorCurtain", () => Strings.SectionBodyOutfit),
        new("SLA_ArmorPartTop", () => Strings.SectionParts),
        new("SLA_ArmorPartBottom", () => Strings.SectionParts),
        new("SLA_ArmorFemaleOnly", () => Strings.SectionParts),
        new("SLA_HasSleeves", () => Strings.SectionParts),
        new("SLA_Brabikini", () => Strings.SectionChest),
        new("SLA_PastiesNipple", () => Strings.SectionChest),
        new("SLA_PantsNormal", () => Strings.SectionBottom, "SLA/Pants"),
        new("SLA_MicroHotpants", () => Strings.SectionBottom, "SLA/Pants"),
        new("SLA_PelvicCurtain", () => Strings.SectionBottom),
        new("SLA_HasLeggings", () => Strings.SectionLegs),
        new("SLA_HasStockings", () => Strings.SectionLegs),
        new("SLA_FullSkirt", () => Strings.SectionSkirt, "SLA/Skirt"),
        new("SLA_MiniSkirt", () => Strings.SectionSkirt, "SLA/Skirt"),
        new("SLA_MicroSkirt", () => Strings.SectionSkirt, "SLA/Skirt"),
        new("SLA_ShowgirlSkirt", () => Strings.SectionSkirt),
        new("SLA_PantiesNormal", () => Strings.SectionPanties, "SLA/Panties"),
        new("SLA_ThongT", () => Strings.SectionPanties, "SLA/Panties"),
        new("SLA_ThongLowleg", () => Strings.SectionPanties, "SLA/Panties"),
        new("SLA_ThongGstring", () => Strings.SectionPanties, "SLA/Panties"),
        new("SLA_ThongCString", () => Strings.SectionPanties, "SLA/Panties"),
        new("SLA_PastiesCrotch", () => Strings.SectionPanties, "SLA/Panties"),
        new("SLA_BootsHeels", () => Strings.SectionShoes, "SLA/Heels"),
        new("SLA_KillerHeels", () => Strings.SectionShoes, "SLA/Heels"),
        new("SLA_ArmorCapeFull", () => Strings.SectionCape, "SLA/Cape"),
        new("SLA_ArmorCapeMini", () => Strings.SectionCape, "SLA/Cape"),
        new("SLA_Earrings", () => Strings.SectionJewelry),
        new("SLA_PiercingNose", () => Strings.SectionJewelry),
        new("SLA_PiercingLips", () => Strings.SectionJewelry),
        new("SLA_PiercingNipple", () => Strings.SectionJewelry),
        new("SLA_PiercingBelly", () => Strings.SectionJewelry),
        new("SLA_PiercingVulva", () => Strings.SectionJewelry),
        new("SLA_PiercingClit", () => Strings.SectionJewelry),
        new("SLA_AnalPlug", () => Strings.SectionToys),
        new("SLA_AnalPlugTail", () => Strings.SectionToys),
        new("SLA_AnalPlugBeads", () => Strings.SectionToys),
        new("SLA_VaginalBeads", () => Strings.SectionToys),
        new("SLA_VaginalDildo", () => Strings.SectionToys),
    ];

    private static readonly Dictionary<string, int> Ranks = Entries.Index().ToDictionary(e => e.Item.EditorId, e => e.Index, StringComparer.Ordinal);

    public static OutfitSection Of(string editorId) =>
        Ranks.TryGetValue(editorId, out var rank)
            ? new(Entries[rank].Section(), Entries[rank].ExclusiveGroup, rank, Region(Entries[rank].Section()))
            : new(Strings.SectionOther, Region: BodyRegions.Other);

    private static string Region(string section) =>
        section == Strings.SectionBodyOutfit || section == Strings.SectionParts ? BodyRegions.WholeBody
        : section == Strings.SectionChest ? BodyRegions.Top
        : section == Strings.SectionBottom || section == Strings.SectionSkirt || section == Strings.SectionPanties ? BodyRegions.Bottom
        : section == Strings.SectionLegs || section == Strings.SectionShoes ? BodyRegions.LegsAndFeet
        : section == Strings.SectionCape || section == Strings.SectionJewelry || section == Strings.SectionToys ? BodyRegions.Accessories
        : BodyRegions.Other;

    private sealed record Entry(string EditorId, Func<string> Section, string? ExclusiveGroup = null);
}
