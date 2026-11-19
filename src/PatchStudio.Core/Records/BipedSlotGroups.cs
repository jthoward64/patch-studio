// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Records;

public enum SlotGroupKind
{
    Head,
    Torso,
    Arms,
    Legs,
    Limbs,
    Pelvis,
    Accessories,
}

/// <param name="Kind">What the slots cover.</param>
/// <param name="Slots">The biped slots.</param>
public sealed record BipedSlotGroup(SlotGroupKind Kind, IReadOnlySet<int> Slots);

/// <summary>Biped slots grouped by the part of the body they cover, for narrowing by several at once.</summary>
public static class BipedSlotGroups
{
    /// <returns>The game's groups, in menu order; a group without slots is left out.</returns>
    public static IReadOnlyList<BipedSlotGroup> For(GameRelease release) => KnownGames.For(release).SlotGroups;

    /// <summary>A game's groups from the slots each part of the body has, the limbs being the arms and legs.</summary>
    internal static IReadOnlyList<BipedSlotGroup> Of(int[] head, int[] torso, int[] arms, int[] legs, int[] pelvis, int[] accessories) =>
    [
        .. new BipedSlotGroup[]
        {
            new(SlotGroupKind.Head, head.ToHashSet()),
            new(SlotGroupKind.Torso, torso.ToHashSet()),
            new(SlotGroupKind.Arms, arms.ToHashSet()),
            new(SlotGroupKind.Legs, legs.ToHashSet()),
            new(SlotGroupKind.Limbs, arms.Concat(legs).ToHashSet()),
            new(SlotGroupKind.Pelvis, pelvis.ToHashSet()),
            new(SlotGroupKind.Accessories, accessories.ToHashSet()),
        }.Where(g => g.Slots.Count > 0),
    ];
}
