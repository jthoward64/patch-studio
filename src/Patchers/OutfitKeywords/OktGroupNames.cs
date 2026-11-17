// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Full names for <c>Keywords.json</c>'s groups that it names by acronym.</summary>
internal static class OktGroupNames
{
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["ANDD Female"] = "Advanced Nudity Detection (AND), female",
        ["ANDD Male"] = "Advanced Nudity Detection (AND), male",
        ["ORF"] = "Outfit Recognition Framework (ORF)",
        ["SLA"] = "SexLab Aroused (SLA)",
        ["BARE"] = "Brimming Arousal Reveals Everything (BARE)",
        ["CAEKD"] = "Clothing & Armor Exposure Keyword Distribution (CAEKD)",
    };

    /// <returns>The group's own name when it is not an acronym.</returns>
    public static string Of(string group) => Names.GetValueOrDefault(group, group);
}
