// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Outfit Reaction Framework's keywords by what they describe.</summary>
internal static class OrfSections
{
    private static readonly HashSet<string> Colors =
    [
        with(StringComparer.Ordinal), "ORF_Red", "ORF_Blue", "ORF_Green", "ORF_Yellow", "ORF_Black", "ORF_Grey", "ORF_Brown", "ORF_White", "ORF_Pink", "ORF_Purple", "ORF_Silver", "ORF_Gold", "ORF_Colourful",
    ];

    private static readonly Dictionary<string, Func<string>> Sections = new(StringComparer.Ordinal)
    {
        ["ORF_Dress"] = () => Strings.SectionGarment,
        ["ORF_Robes"] = () => Strings.SectionGarment,
        ["ORF_Hooded"] = () => Strings.SectionGarment,
        ["ORF_Bra"] = () => Strings.SectionVisibleUnderwear,
        ["ORF_Underwear"] = () => Strings.SectionVisibleUnderwear,
        ["ORF_Leather"] = () => Strings.SectionMake,
        ["ORF_Tight"] = () => Strings.SectionMake,
        ["ORF_Sturdy"] = () => Strings.SectionMake,
        ["ORF_Flimsy"] = () => Strings.SectionMake,
        ["ORF_Transparent"] = () => Strings.SectionMake,
        ["ORF_Cleavage"] = () => Strings.SectionExposure,
        ["ORF_ShortSkirt"] = () => Strings.SectionExposure,
        ["ORF_Revealing"] = () => Strings.SectionExposure,
        ["ORF_NearlyNaked"] = () => Strings.SectionExposure,
        ["ORF_Classy"] = () => Strings.SectionStyle,
        ["ORF_Scruffy"] = () => Strings.SectionStyle,
        ["ORF_Intimidating"] = () => Strings.SectionStyle,
        ["ORF_OutOfPlace"] = () => Strings.SectionStyle,
        ["ORF_FromOtherGame"] = () => Strings.SectionStyle,
        ["ORF_Inappropriate"] = () => Strings.SectionStyle,
    };

    public static string Of(string editorId) =>
        Colors.Contains(editorId) ? Strings.SectionColor : Sections.TryGetValue(editorId, out var section) ? section() : Strings.SectionOther;
}
