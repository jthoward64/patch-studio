// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Every kind of filter, in the order the Filters flyout shows them.</summary>
internal static class FilterKinds
{
    private static readonly FilterHeading Slots = new(() => Strings.ColumnSlots, oneAtATime: true);

    private static readonly FilterHeading AllTraits = new(() => Strings.TraitsTitle);

    public static readonly FilterKind Named = new("named", ["named"], () => Strings.ChipNamed, () => Strings.ChipNotNamed, k => k.Named, heading: FilterHeading.Status);

    public static readonly FilterKind Playable = new("playable", ["playable"], () => Strings.ChipPlayable, () => Strings.ChipNotPlayable, k => k.Playable, heading: FilterHeading.Status);

    public static readonly FilterKind Changed = new("changed", ["edited", "changed"], () => Strings.ChipChanged, null, _ => true, heading: FilterHeading.Status);

    public static readonly FilterKind Plugin = new("plugin", ["in", "plugin"], () => Strings.ChipPlugin, () => Strings.ChipNotPlugin, _ => true);

    public static readonly FilterKind Framework = new("framework", ["game", "fw"], () => Strings.ChipFramework, () => Strings.ChipNotFramework, _ => true, several: true);

    public static readonly FilterKind Outfit = new("outfit", ["outfit"], () => Strings.ChipOutfit, () => Strings.ChipNotOutfit, k => k.Name == "Armor", several: true);

    public static readonly FilterKind Race = new("race", ["race"], () => Strings.ChipRace, () => Strings.ChipNotRace, k => k.Raced, several: true);

    public static readonly FilterKind Uses = new("uses", ["slot", "uses"], () => Strings.ChipUses, () => Strings.ChipNotUses, k => k.Slotted, several: true, heading: Slots);

    public static readonly FilterKind UsesOnly = new("usesOnly", ["only"], () => Strings.ChipUsesOnly, () => Strings.ChipNotUsesOnly, k => k.Slotted, SlotTest.Within, heading: Slots);

    public static readonly FilterKind Keyword = new("keyword", ["kw", "keyword"], () => Strings.ChipKeyword, () => Strings.ChipNotKeyword, _ => true, several: true);

    public static readonly FilterKind Traits = new("traits", ["trait", "traits"], () => Strings.ChipTraits, () => Strings.ChipNotTraits, _ => true, several: true, heading: AllTraits);

    public static readonly FilterKind Trait = new("trait", [], () => Strings.ChipTrait, () => Strings.ChipNotTrait, _ => true, several: true, title: () => Strings.FacetTraitsOf, heading: AllTraits, inSections: true);

    public static readonly FilterKind PoorFit = new("poorFit", ["poorfit"], () => Strings.ChipPoorFit, null, k => k.Name == "Armor");

    public static readonly FilterKind Flag = new("flag", ["flag"], () => Strings.ChipFlag, null, _ => true);

    public static readonly FilterKind SameMeshes = new("sameMeshes", [], () => "", null, _ => true);

    public static readonly FilterKind SameSet = new("sameSet", [], () => "", null, k => k.Name == "Armor");

    public static readonly FilterKind Layer = new("layer", [], () => Strings.ChipLayer, () => Strings.ChipNotLayer, _ => true);

    /// <returns>The kind with that ID; null for none.</returns>
    public static FilterKind? ById(string id) => All.FirstOrDefault(k => k.Id == id);

    public static IReadOnlyList<FilterKind> All { get; } = [Named, Playable, Changed, Plugin, Framework, Outfit, Race, Uses, UsesOnly, Keyword, Traits, Trait, PoorFit, Flag, SameMeshes, SameSet, Layer];
}
