// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>What each pack's keywords do in game, by its category.</summary>
internal static class PackHelp
{
    private static readonly Dictionary<string, string> ByCategory = new(StringComparer.Ordinal)
    {
        [SkyrimPacks.OcfName] = Strings.HelpOcf,
        [SkyrimPacks.WaccfName] = Strings.HelpWaccf,
        [SkyrimPacks.SexLab] = Strings.HelpSexLab,
        [Strings.CategoryHeels] = Strings.HelpHeels,
        [Boobies.Name] = Strings.HelpBoobies,
        [HelmetToggle.Name] = Strings.HelpHelmetToggle,
        [Strings.CategoryWeaponTypes] = Strings.HelpWeaponTypes,
        [Strings.CategoryShieldTypes] = Strings.HelpShieldTypes,
        [EatingAnimations.Name] = Strings.HelpEatingAnimations,
        [Interactions.Dlh] = Strings.HelpDlh,
        [Interactions.Fpi] = Strings.HelpFpi,
        [Interactions.Ii] = Strings.HelpIi,
        [Fallout4Packs.Iaf] = Strings.HelpIaf,
    };

    /// <summary>Help by category and section, as <see cref="Kit.KeywordLayout.Build(IEnumerable{PatchStudio.Contract.TraitInfo}, IReadOnlySet{string}?, IReadOnlySet{string}?, Func{string, string?, string?}?)"/> takes it.</summary>
    public static string? Of(string category, string? section) => section is null ? ByCategory.GetValueOrDefault(category) : null;
}
