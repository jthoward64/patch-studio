// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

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
    private static readonly IReadOnlyList<BipedSlotGroup> Skyrim = Groups(
        head: [30, 31, 41, 42, 43, 44, 55],
        torso: [32, 46, 56, 57],
        arms: [33, 34, 58, 59],
        legs: [37, 38, 53, 54],
        pelvis: [49, 52],
        accessories: [35, 36, 45, 47, 48, 60, 61]);

    private static readonly IReadOnlyList<BipedSlotGroup> Fallout4 = Groups(
        head: [30, 31, 32, 46, 47, 48, 49, 52],
        torso: [33, 36, 41],
        arms: [34, 35, 37, 38, 42, 43],
        legs: [39, 40, 44, 45],
        pelvis: [],
        accessories: [50, 51, 54, 58]);

    /// <returns>The game's groups, in menu order; a group without slots is left out.</returns>
    public static IReadOnlyList<BipedSlotGroup> For(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim => Skyrim,
        GameCategory.Fallout4 => Fallout4,
        _ => throw new NotSupportedException($"Unsupported game: {release}"),
    };

    private static IReadOnlyList<BipedSlotGroup> Groups(int[] head, int[] torso, int[] arms, int[] legs, int[] pelvis, int[] accessories) =>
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
