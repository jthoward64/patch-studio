// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>The one number the game keeps for an NPC's level, a fixed level or thousandths of the player's, converted as Mutagen does.</summary>
public static class NpcLevelNumber
{
    // NpcConfiguration.cs FillBinaryLevelCustom and WriteBinaryLevelCustom (Mutagen 0.54.4); Fallout 4's Npc.cs alike

    /// <summary>A fixed level read as a multiple of the player's.</summary>
    public static float AsMult(short level) => (ushort)level / 1000f;

    /// <summary>A multiple of the player's level read as a fixed level.</summary>
    public static short AsLevel(float mult) => (short)(ushort)(mult * 1000);
}
