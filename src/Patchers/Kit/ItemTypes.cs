// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>Record type sets Traits apply to.</summary>
public static class ItemTypes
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

    /// <summary>Fallout 4 armor and weapons, and the object mods that change them.</summary>
    public static readonly IReadOnlySet<string> ArmorWeaponAndMods = new HashSet<string> { "Armor", "Weapon", "ArmorModification", "WeaponModification" };

    /// <summary>Records that sit in an inventory, and Fallout 4's armor and weapon object mods.</summary>
    public static readonly IReadOnlySet<string> InventoryAndMods = new HashSet<string>(Inventory) { "ArmorModification", "WeaponModification" };

    public static readonly IReadOnlySet<string> Location = new HashSet<string> { "Location" };

    public static readonly IReadOnlySet<string> MagicEffect = new HashSet<string> { "MagicEffect" };

    public static readonly IReadOnlySet<string> Actor = new HashSet<string> { "Npc", "Race" };

    /// <summary>Inventory records and harvestable plants.</summary>
    public static readonly IReadOnlySet<string> InventoryAndFlora = new HashSet<string>(Inventory) { "Flora" };
}
