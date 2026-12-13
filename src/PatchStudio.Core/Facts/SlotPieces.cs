// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Facts;

/// <summary>The piece of an outfit an armor's biped slots make it, for records no keyword says the piece of.</summary>
public static class SlotPieces
{
    // a body slot outranks the rest, so a suit with gloves is a body piece
    private static readonly (int[] Slots, string Piece)[] Skyrim =
        [([32], "armorBody"), ([30, 31], "helmet"), ([33, 34], "armorHands"), ([37, 38], "armorFeet"), ([39], "shield"), ([42], "circlet"), ([35], "necklace"), ([36], "ring")];

    // underarmor and armor torso slots are body pieces; leg pieces cover the feet, as Fallout 4 has no feet slot
    private static readonly (int[] Slots, string Piece)[] Fallout4 =
        [([33, 36, 41], "armorBody"), ([30, 31, 46], "helmet"), ([34, 35, 37, 38, 42, 43], "armorHands"), ([39, 40, 44, 45], "armorFeet"), ([51], "ring")];

    /// <returns>The piece the slots make an armor of the game; null for slots that make none.</returns>
    /// <param name="game">The game.</param>
    /// <param name="slots">The armor's biped slots, by number from 30; null for none.</param>
    public static string? Of(GameCategory game, IReadOnlySet<int>? slots) =>
        slots is null ? null : (game == GameCategory.Fallout4 ? Fallout4 : Skyrim).FirstOrDefault(p => p.Slots.Any(slots.Contains)).Piece;
}
