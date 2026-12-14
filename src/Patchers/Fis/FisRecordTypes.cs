// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>The record types FIS tags: the inventory's, leveled lists, and the holotapes, components, quests, messages and activators Complex Sorter tags too.</summary>
internal static class FisRecordTypes
{
    public static readonly IReadOnlySet<string> Tagged = new HashSet<string>([.. ItemTypes.Inventory, "LeveledItem", "Holotape", "Component", "Quest", "Message", "Activator"], StringComparer.Ordinal);
}
