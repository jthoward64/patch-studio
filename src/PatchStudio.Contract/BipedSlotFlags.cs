// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>Biped slots by number, as the games store them: a flag per slot from 30.</summary>
public static class BipedSlotFlags
{
    /// <summary>The lowest slot number.</summary>
    public const int First = 30;

    /// <summary>The highest slot number.</summary>
    public const int Last = 61;

    /// <summary>The slots whose flags are set.</summary>
    public static HashSet<int> Slots(uint flags) => [.. Enumerable.Range(First, Last - First + 1).Where(s => (flags & (1u << (s - First))) != 0)];

    /// <summary>The flags for the slots.</summary>
    public static uint Of(IEnumerable<int> slots) => slots.Aggregate(0u, (flags, s) => flags | (1u << (s - First)));
}
