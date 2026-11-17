// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Vanilla;

internal static class ItemTypes
{
    public static readonly IReadOnlySet<string> Armor = new HashSet<string> { "Armor" };

    public static readonly IReadOnlySet<string> Weapon = new HashSet<string> { "Weapon" };

    public static readonly IReadOnlySet<string> ArmorAndWeapon = new HashSet<string> { "Armor", "Weapon" };

    public static readonly IReadOnlySet<string> Ingestible = new HashSet<string> { "Ingestible" };

    /// <summary>Records that sit in an inventory.</summary>
    public static readonly IReadOnlySet<string> Inventory = new HashSet<string>
    {
        "Armor", "Weapon", "Ammunition", "Book", "Ingestible", "Ingredient", "MiscItem", "SoulGem", "Key", "Scroll", "Light",
    };
}
