// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Every kind of filter, in the order the Filters flyout shows them.</summary>
internal static class FilterKinds
{
    public static readonly FilterKind Plugin = new(["in", "plugin"], Strings.ChipPlugin, Strings.ChipNotPlugin, _ => true);

    public static readonly FilterKind Framework = new(["game", "fw"], Strings.ChipFramework, Strings.ChipNotFramework, _ => true);

    public static readonly FilterKind Outfit = new(["outfit"], Strings.ChipOutfit, Strings.ChipNotOutfit, k => k.Name == "Armor");

    public static readonly FilterKind Race = new(["race"], Strings.ChipRace, Strings.ChipNotRace, k => k.Raced);

    public static readonly FilterKind Uses = new(["slot", "uses"], Strings.ChipUses, Strings.ChipNotUses, k => k.Slotted);

    public static readonly FilterKind UsesOnly = new(["only"], Strings.ChipUsesOnly, Strings.ChipNotUsesOnly, k => k.Slotted, SlotTest.Within);

    public static readonly FilterKind Keyword = new(["kw", "keyword"], Strings.ChipKeyword, Strings.ChipNotKeyword, _ => true);

    public static readonly FilterKind Traits = new(["trait", "traits"], Strings.ChipTraits, Strings.ChipNotTraits, _ => true);

    public static readonly FilterKind Trait = new([], Strings.ChipTrait, Strings.ChipNotTrait, _ => true, title: Strings.FacetTraitsOf);

    public static readonly FilterKind Named = new(["named"], Strings.ChipNamed, Strings.ChipNotNamed, k => k.Named, title: Strings.FacetName);

    public static readonly FilterKind Flag = new(["flag"], Strings.ChipFlag, null, _ => true);

    public static readonly FilterKind Changed = new(["edited", "changed"], Strings.ChipChanged, null, _ => true);

    public static readonly FilterKind SameMeshes = new([], "", null, _ => true);

    public static IReadOnlyList<FilterKind> All { get; } = [Plugin, Framework, Outfit, Race, Uses, UsesOnly, Keyword, Traits, Trait, Named, Flag, Changed, SameMeshes];
}
