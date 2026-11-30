// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>What each vocabulary, and the parts of Advanced Nudity Detection that need it, mean in game.</summary>
internal static class OutfitHelp
{
    private static readonly ModKey And = ModKey.FromFileName("Advanced Nudity Detection.esp");

    private static readonly ModKey Bare = ModKey.FromFileName("BARE_ArousalUndress.esp");

    /// <returns>Help by category and section, as <see cref="KeywordLayout.Build(IEnumerable{PatchStudio.Contract.TraitInfo}, IReadOnlySet{string}?, IReadOnlySet{string}?, Func{string, string?, string?}?)"/> takes it.</returns>
    public static Func<string, string?, string?> For(Catalog catalog, IModlistContext modlist)
    {
        var groups = catalog.Groups.ToDictionary(g => GroupNames.Of(g.Name), g => g.Name, StringComparer.Ordinal);
        groups[Strings.GroupCaekdFemale] = groups[Strings.GroupCaekdMale] = "CAEKD";
        return (category, section) => groups.GetValueOrDefault(category) is { } group ? section is null ? Of(group, modlist) : SectionOf(group, section) : null;
    }

    private static string? Of(string group, IModlistContext modlist) => group switch
    {
        "Modesty" => modlist.IsActive(And) ? $"{Strings.HelpModesty} {Strings.HelpModestyWithAnd}" : Strings.HelpModesty,
        "ANDD Female" => modlist.IsActive(Bare) ? $"{Strings.HelpAnd} {Strings.HelpAndWithBare}" : Strings.HelpAnd,
        "ANDD Male" => modlist.IsActive(Bare) ? $"{Strings.HelpAndMale} {Strings.HelpAndWithBare}" : Strings.HelpAndMale,
        "ORF" => Strings.HelpOrf,
        "SLA" => Strings.HelpSla,
        "Licenses" => Strings.HelpLicenses,
        "BARE" => Strings.HelpBare,
        "CAEKD" => Strings.HelpCaekd,
        _ => null,
    };

    private static string? SectionOf(string group, string section) => group is "ANDD Female" or "ANDD Male" ? AndSections.GetValueOrDefault(section) : null;

    private static readonly Dictionary<string, string> AndSections = new(StringComparer.Ordinal)
    {
        [Name("ChestCurtain")] = Strings.FormatHelpAndCurtain(Name("ChestFlashRisk")),
        [Name("PelvicCurtain")] = Strings.FormatHelpAndCurtain(Name("PelvicFlashRisk")),
        [Name("AssCurtain")] = Strings.FormatHelpAndCurtain(Name("AssFlashRisk")),
        [Name("Miniskirt")] = Strings.FormatHelpAndMiniskirt(Name("PelvicFlashRisk"), Name("AssFlashRisk")),
        [Name("ChestFlashRisk")] = Strings.HelpAndFlashRisk,
        [Name("PelvicFlashRisk")] = Strings.HelpAndFlashRisk,
        [Name("AssFlashRisk")] = Strings.HelpAndFlashRisk,
    };

    private static string Name(string part) => DisplayNames.FromEditorId(part);
}
