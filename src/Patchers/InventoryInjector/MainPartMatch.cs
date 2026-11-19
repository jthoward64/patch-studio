// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.SkyUIEntry;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary><c>MainPartProperty</c>: the slot is the first of the part mask in precedence order.</summary>
internal sealed record MainPartMatch(uint Slot) : IMatch
{
    public bool Match(InventoryEntry entry, string member) =>
        entry.Members.GetValueOrDefault(member) is double value && ((uint)value & Slot) != 0 && Lookups.MainPart((uint)value) == Slot;
}
