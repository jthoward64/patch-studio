// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>The enum names a rule may use, from InventoryInjector's <c>Defines</c>; every lookup ignores case.</summary>
internal static class Lookups
{
    public static readonly Dictionary<string, double> FormTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [""] = 0,
        ["Ammo"] = 42,
        ["Armor"] = 26,
        ["Book"] = 27,
        ["Enchantment"] = 21,
        ["Ingredient"] = 30,
        ["Key"] = 45,
        ["Light"] = 31,
        ["MiscItem"] = 32,
        ["Potion"] = 46,
        ["Scroll"] = 23,
        ["Spell"] = 22,
        ["SoulGem"] = 52,
        ["Weapon"] = 41,
    };

    public static readonly Dictionary<string, double> EquipTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Head"] = 0,
        ["Hair"] = 1,
        ["LongHair"] = 2,
        ["Body"] = 3,
        ["Forearms"] = 4,
        ["Hands"] = 5,
        ["Shield"] = 6,
        ["Calves"] = 7,
        ["Feet"] = 8,
        ["Circlet"] = 9,
        ["Amulet"] = 10,
        ["Ears"] = 11,
        ["Ring"] = 12,
        ["Tail"] = 13,
    };

    public static readonly Dictionary<string, string> ArmorSubTypeDisplays = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Head"] = "$Head",
        ["Hair"] = "$Head",
        ["LongHair"] = "$Head",
        ["Body"] = "$Body",
        ["Forearms"] = "$Forearms",
        ["Hands"] = "$Hands",
        ["Shield"] = "$Shield",
        ["Calves"] = "$Calves",
        ["Feet"] = "$Feet",
        ["Circlet"] = "$Circlet",
        ["Amulet"] = "$Amulet",
        ["Ears"] = "$Ears",
        ["Ring"] = "$Ring",
        ["Tail"] = "$Tail",
    };

    public static readonly Dictionary<string, double> WeightClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Light"] = 0,
        ["Heavy"] = 1,
        ["Clothing"] = 3,
        ["Jewelry"] = 4,
    };

    public static readonly Dictionary<string, double> WeaponTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Melee"] = 0,
        ["Sword"] = 1,
        ["Dagger"] = 2,
        ["WarAxe"] = 3,
        ["Mace"] = 4,
        ["Greatsword"] = 5,
        ["Battleaxe"] = 6,
        ["Warhammer"] = 7,
        ["Bow"] = 8,
        ["Crossbow"] = 9,
        ["Staff"] = 10,
        ["Pickaxe"] = 11,
        ["WoodAxe"] = 12,
    };

    // no Warhammer: assigning it sets the subtype but not its display
    public static readonly Dictionary<string, string> WeaponSubTypeDisplays = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Melee"] = "$Melee",
        ["Sword"] = "$Sword",
        ["Dagger"] = "$Dagger",
        ["WarAxe"] = "$War Axe",
        ["Mace"] = "$Mace",
        ["Greatsword"] = "$Greatsword",
        ["Battleaxe"] = "$Battleaxe",
        ["Bow"] = "$Bow",
        ["Crossbow"] = "$Crossbow",
        ["Staff"] = "$Staff",
        ["Pickaxe"] = "$Pickaxe",
        ["WoodAxe"] = "$Wood Axe",
    };

    public static readonly Dictionary<string, double> AnimationTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["HandToHandMelee"] = 0,
        ["OneHandSword"] = 1,
        ["OneHandDagger"] = 2,
        ["OneHandAxe"] = 3,
        ["OneHandMace"] = 4,
        ["TwoHandSword"] = 5,
        ["TwoHandAxe"] = 6,
        ["Bow"] = 7,
        ["Staff"] = 8,
        ["Crossbow"] = 9,
    };

    // Armor.h PartMaskPrecedence
    private static readonly uint[] Precedence =
        [0x4, 0x2, 0x8, 0x10, 0x80, 0x100, 0x200, 0x20, 0x40, 0x800, 0x2000, 0x1, 0x1000, 0x400, .. Enumerable.Range(14, 18).Select(i => 1u << i)];

    public static uint MainPart(uint mask) => Precedence.FirstOrDefault(slot => (mask & slot) != 0);
}
