// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.SkyUIEntry;

/// <summary>Sets an entry's icon as <c>InventoryIconSetter.as</c> does for armor and weapons.</summary>
internal static class InventoryIcons
{
    public static void Fill(InventoryEntry entry)
    {
        var subType = entry.Members.GetValueOrDefault("subType") as double?;
        var (label, color, source) = entry.IsArmor
            ? Armor(entry.Members.GetValueOrDefault("weightClass") as double?, subType)
            : Weapon(subType);
        entry.Set("iconLabel", label, source);
        entry.Set("iconColor", (double)color, source);
    }

    // Armor.WEIGHT_ and EQUIP_ values
    private static (string Label, int Color, string Source) Armor(double? weightClass, double? subType)
    {
        var (prefix, color, kind) = weightClass switch
        {
            0 => ("lightarmor", 0x756000, Strings.KindLightArmor),
            1 => ("armor", 0x6B7585, Strings.KindHeavyArmor),
            4 => (null, 0xEDDA87, Strings.KindJewelry),
            _ => ("clothing", 0xEDDA87, Strings.KindClothing),
        };
        var part = subType switch
        {
            0 or 1 or 2 => "head",
            3 or 13 => "body",
            5 => "hands",
            4 => "forearms",
            8 => "feet",
            7 => "calves",
            6 => "shield",
            _ => null,
        };
        // light and heavy armor and jewelry take the jewelry icons; clothing leaves jewelry on the default
        var jewelry = subType switch
        {
            10 => "armor_amulet",
            12 => "armor_ring",
            9 => "armor_circlet",
            _ => null,
        };
        var label = prefix is null || (prefix != "clothing" && part is null) ? jewelry : part is null ? null : $"{prefix}_{part}";
        return (label ?? "default_armor", color, Strings.FormatIconFor(kind));
    }

    // Weapon.TYPE_ values
    private static (string Label, int Color, string Source) Weapon(double? subType) => (subType switch
    {
        1 => "weapon_sword",
        2 => "weapon_dagger",
        3 => "weapon_waraxe",
        4 => "weapon_mace",
        5 => "weapon_greatsword",
        6 => "weapon_battleaxe",
        7 => "weapon_hammer",
        8 => "weapon_bow",
        9 => "weapon_crossbow",
        10 => "weapon_staff",
        11 => "weapon_pickaxe",
        12 => "weapon_woodaxe",
        _ => "default_weapon",
    }, 0xA4A5BF, Strings.IconForWeaponType);
}
