// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>What the outfit list can be narrowed by.</summary>
internal static class OutfitFilterKinds
{
    public static FilterKind InLayer { get; } = new("OutfitInLayer", [], () => Strings.OutfitInLayer, () => Strings.OutfitNotInLayer, _ => false, heading: FilterHeading.Status);

    public static FilterKind Tied { get; } = new("OutfitTied", [], () => Strings.OutfitTied, () => Strings.OutfitNotTied, _ => false, heading: FilterHeading.Status);

    public static FilterKind Group { get; } = new("OutfitGroup", [], () => Strings.OutfitInGroup, () => Strings.OutfitNotInGroup, _ => false, several: true, title: () => Strings.BodySlideGroups);

    /// <summary>A preset meant for one of the outfit's groups.</summary>
    public static FilterKind Preset { get; } = new("OutfitPreset", [], () => Strings.OutfitSupports, () => Strings.OutfitNotSupports, _ => false, several: true, title: () => Strings.OutfitPresets);

    /// <summary>Each, in the order the Filters flyout shows them.</summary>
    public static IReadOnlyList<FilterKind> All { get; } = [InLayer, Tied, Group, Preset];

    /// <returns>What can be filtered by in a modlist.</returns>
    public static IReadOnlyList<FilterOffer> Offers(ModlistOutfits outfits) =>
    [
        new(InLayer, "", true),
        new(Tied, "", true),
        .. outfits.Outfits.Groups.Select(g => new FilterOffer(Group, g, g)),
        .. outfits.Presets.Select(p => new FilterOffer(Preset, p.Label, p.Id)),
    ];

    /// <returns>The keys of a kind's values the outfit has.</returns>
    public static IEnumerable<object> KeysOf(FilterKind kind, OutfitRow row) =>
        kind == Group ? row.Membership.Groups
        : kind == Preset ? row.Membership.Presets.Cast<object>()
        : (kind == Tied ? row.IsTied : row.InLayer) ? [true]
        : [];

    public static bool Has(OutfitRow row, FilterOffer value) =>
        value.Key is PresetId preset ? row.Membership.Presets.Contains(preset) : KeysOf(value.Kind, row).Contains(value.Key);
}
