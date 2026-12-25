// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>What the NPC list can be narrowed by.</summary>
internal static class NpcFilterKinds
{
    /// <summary>A face mod gives it a face of its own, or it takes another NPC's; on until taken off, so neither every NPC of the game nor fixes to head parts
    /// and tints by gameplay mods are listed.</summary>
    public static FilterKind Faces { get; } = new("NpcFaces", [], () => Strings.NpcFilterFaces, () => Strings.NpcFilterNoFaces, _ => false, heading: FilterHeading.Status);

    public static FilterKind Chosen { get; } = new("NpcChosen", [], () => Strings.NpcFilterChosen, () => Strings.NpcFilterNotChosen, _ => false, heading: FilterHeading.Status);

    public static FilterKind Templated { get; } = new("NpcTemplated", [], () => Strings.NpcFilterTemplated, () => Strings.NpcFilterOwnFace, _ => false, heading: FilterHeading.Status);

    public static FilterKind Mod { get; } = new("NpcMod", [], () => Strings.NpcFilterMod, () => Strings.NpcFilterNotMod, _ => false, several: true, title: () => Strings.NpcFilterMods);

    public static FilterKind Flag { get; } = new("NpcFlag", [], () => Strings.NpcFilterFlagged, () => Strings.NpcFilterNotFlagged, _ => false, several: true, title: () => Strings.NpcFilterFlags);

    /// <summary>Each, in the order the Filters flyout shows them.</summary>
    public static IReadOnlyList<FilterKind> All { get; } = [Faces, Chosen, Templated, Mod, Flag];

    /// <summary>The offer turned on when the list is first read.</summary>
    public static FilterOffer HasFaces { get; } = new(Faces, "", true);

    /// <summary>NPCs whose FaceGen mesh lacks a head part their record gives them.</summary>
    public static FilterOffer FaceGen { get; } = new(Flag, Strings.NpcFlagFaceGen, NpcFlag.FaceGen);

    /// <returns>What NPCs can be filtered by.</returns>
    public static IReadOnlyList<FilterOffer> Offers(IEnumerable<NpcRow> rows) =>
    [
        HasFaces,
        new(Chosen, "", true),
        new(Templated, "", true),
        .. rows.Where(r => r.Npc.Options.Count > 1).SelectMany(r => r.Npc.Options.Select(o => o.Mod)).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase)
            .Select(m => new FilterOffer(Mod, m, m)),
        new(Flag, Strings.NpcFlagDisabled, NpcFlag.Disabled),
        new(Flag, Strings.NpcFlagRace, NpcFlag.Race),
        FaceGen,
        new(Flag, Strings.NpcFlagWarning, NpcFlag.Warning),
    ];

    /// <returns>The keys of a kind's values the NPC has.</returns>
    public static IEnumerable<object> KeysOf(FilterKind kind, NpcRow row) =>
        kind == Mod ? row.Npc.Options.Select(o => o.Mod).Distinct(StringComparer.OrdinalIgnoreCase)
        : kind == Flag ? row.Flags.Cast<object>()
        : (kind == Faces ? row.HasFaces || row.Choice?.Donor is not null : kind == Chosen ? row.Choice is not null : row.Npc.Template is not null) ? [true]
        : [];
}
