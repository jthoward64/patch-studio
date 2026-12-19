// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>What the NPC list can be narrowed by.</summary>
internal static class NpcFilterKinds
{
    /// <summary>A face mod gives it a face of its own; on until taken off, so fixes to head parts and tints do not list every NPC a gameplay mod touches.</summary>
    public static FilterKind Faces { get; } = new("NpcFaces", [], () => Strings.NpcFilterFaces, () => Strings.NpcFilterNoFaces, _ => false);

    public static FilterKind Chosen { get; } = new("NpcChosen", [], () => Strings.NpcFilterChosen, () => Strings.NpcFilterNotChosen, _ => false);

    public static FilterKind Templated { get; } = new("NpcTemplated", [], () => Strings.NpcFilterTemplated, () => Strings.NpcFilterOwnFace, _ => false);

    public static FilterKind Mod { get; } = new("NpcMod", [], () => Strings.NpcFilterMod, () => Strings.NpcFilterNotMod, _ => false, title: () => Strings.NpcFilterMods);

    public static FilterKind Flag { get; } = new("NpcFlag", [], () => Strings.NpcFilterFlagged, () => Strings.NpcFilterNotFlagged, _ => false, title: () => Strings.NpcFilterFlags);

    /// <summary>Each, in the order the Filters flyout shows them.</summary>
    public static IReadOnlyList<FilterKind> All { get; } = [Faces, Chosen, Templated, Mod, Flag];

    /// <summary>The offer turned on when the list is first read.</summary>
    public static FilterOffer HasFaces { get; } = new(Faces, "", true);

    /// <returns>What NPCs can be filtered by.</returns>
    public static IReadOnlyList<FilterOffer> Offers(IEnumerable<NpcRow> rows) =>
    [
        HasFaces,
        new(Chosen, "", true),
        new(Templated, "", true),
        .. rows.SelectMany(r => r.Npc.Options.Select(o => o.Mod)).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase)
            .Select(m => new FilterOffer(Mod, m, m)),
        new(Flag, Strings.NpcFlagDisabled, NpcFlag.Disabled),
        new(Flag, Strings.NpcFlagRace, NpcFlag.Race),
        new(Flag, Strings.NpcFlagFaceGen, NpcFlag.FaceGen),
    ];

    /// <returns>The keys of a kind's values the NPC has.</returns>
    public static IEnumerable<object> KeysOf(FilterKind kind, NpcRow row) =>
        kind == Mod ? row.Npc.Options.Select(o => o.Mod).Distinct(StringComparer.OrdinalIgnoreCase)
        : kind == Flag ? row.Flags.Cast<object>()
        : (kind == Faces ? row.HasFaces : kind == Chosen ? row.Choice is not null : row.Npc.Template is not null) ? [true]
        : [];
}
