// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Resources;

/// <summary>A record's type as the record list shows it.</summary>
internal static class ItemTypeText
{
    /// <param name="type">An armor type or weapon animation type's member name; any other type, such as a keyword's, is shown as is.</param>
    public static string? Of(string? type) => type switch
    {
        "LightArmor" => Strings.ItemTypeLightArmor,
        "HeavyArmor" => Strings.ItemTypeHeavyArmor,
        "Clothing" => Strings.ItemTypeClothing,
        "HandToHand" or "HandToHandMelee" => Strings.ItemTypeHandToHand,
        "OneHandSword" => Strings.ItemTypeOneHandSword,
        "OneHandDagger" => Strings.ItemTypeOneHandDagger,
        "OneHandAxe" => Strings.ItemTypeOneHandAxe,
        "OneHandMace" => Strings.ItemTypeOneHandMace,
        "TwoHandSword" => Strings.ItemTypeTwoHandSword,
        "TwoHandAxe" => Strings.ItemTypeTwoHandAxe,
        "Bow" => Strings.ItemTypeBow,
        "Staff" => Strings.ItemTypeStaff,
        "Crossbow" => Strings.ItemTypeCrossbow,
        "Gun" => Strings.ItemTypeGun,
        "Grenade" => Strings.ItemTypeGrenade,
        "Mine" => Strings.ItemTypeMine,
        _ => type,
    };
}
