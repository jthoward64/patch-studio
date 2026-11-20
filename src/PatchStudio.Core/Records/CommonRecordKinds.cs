// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Records;

/// <summary>The record types patches most often change, offered before the rest.</summary>
public static class CommonRecordKinds
{
    public static readonly IReadOnlySet<string> Names = new HashSet<string>(StringComparer.Ordinal)
    {
        "Ammunition", "Armor", "ArmorAddon", "Book", "Cell", "Component", "ConstructibleObject", "Container", "Faction", "Ingestible", "Ingredient",
        "Keyword", "LeveledItem", "LeveledNpc", "Location", "MiscItem", "Npc", "ObjectModification", "Outfit", "Perk", "Race", "Spell", "Weapon",
    };
}
