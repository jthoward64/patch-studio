// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Full names for the catalogue's groups it names by acronym, and short ones where its names are not.</summary>
internal static class GroupNames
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

    private static readonly Dictionary<string, string> ShortNames = new(StringComparer.Ordinal)
    {
        ["ANDD Female"] = "AND Female",
        ["ANDD Male"] = "AND Male",
    };

    /// <returns>The group's own name when it is not an acronym.</returns>
    public static string Of(string group) => Names.GetValueOrDefault(group, group);

    /// <summary>The group's short name, by the prefix its keywords use.</summary>
    public static string ShortOf(string group) => ShortNames.GetValueOrDefault(group, group);
}
