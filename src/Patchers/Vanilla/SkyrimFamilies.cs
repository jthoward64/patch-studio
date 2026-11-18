// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

internal static class SkyrimFamilies
{
    private static readonly IReadOnlySet<string> WeaponAndAmmunition = new HashSet<string> { "Weapon", "Ammunition" };

    private static readonly IReadOnlySet<string> Furniture = new HashSet<string> { "Furniture" };

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new("Weight class", "Armor", ItemTypes.Armor, "WeightClass", new HashSet<string> { "ArmorHeavy", "ArmorLight", "ArmorClothing" }),
        new("Slot", "", ItemTypes.Armor, "Slot", new HashSet<string>
        {
            "ArmorCuirass", "ArmorHelmet", "ArmorGauntlets", "ArmorBoots", "ArmorShield",
            "ClothingBody", "ClothingHead", "ClothingHands", "ClothingFeet",
        }),
        new("Armor material", "ArmorMaterial", ItemTypes.Armor, "ArmorMaterial", OfficialTag: true),
        new("Armor material", "DLC1ArmorMaterial", ItemTypes.Armor, "ArmorMaterial"),
        new("Armor material", "DLC2ArmorMaterial", ItemTypes.Armor, "ArmorMaterial"),
        new("Clothing quality", "Clothing", ItemTypes.Armor, "ClothingQuality", new HashSet<string> { "ClothingRich", "ClothingPoor" }),
        new("Jewelry and accessories", "", ItemTypes.Armor, Only: new HashSet<string> { "ArmorJewelry", "JewelryExpensive" }),
        new("Jewelry and accessories", "Clothing", ItemTypes.Armor),
        new("Weapon material", "WeapMaterial", WeaponAndAmmunition, "WeaponMaterial", OfficialTag: true),
        new("Weapon material", "DLC1WeapMaterial", WeaponAndAmmunition, "WeaponMaterial"),
        new("Weapon material", "DLC2WeaponMaterial", WeaponAndAmmunition, "WeaponMaterial"),
        new("Weapon type", "WeapType", ItemTypes.Weapon, "WeaponType"),
        new("Fists perk", "PerkFists", ItemTypes.Armor, "FistsPerk"),
        new("Survival", "Survival_Armor", ItemTypes.Armor, "Warmth", new HashSet<string> { "Survival_ArmorWarm", "Survival_ArmorCold" }),
        new("Survival", "Survival_", ItemTypes.Armor, Only: new HashSet<string> { "Survival_BodyAndHead" }),
        // one vendor keyword per item, each offered on the records it is for
        new("Vendor", "VendorItem", ItemTypes.Armor, "Vendor", new HashSet<string> { "VendorItemArmor", "VendorItemClothing", "VendorItemJewelry" }),
        new("Vendor", "VendorItem", ItemTypes.Weapon, "Vendor", new HashSet<string> { "VendorItemWeapon", "VendorItemStaff" }),
        new("Vendor", "VendorItem", new HashSet<string> { "Ammunition" }, "Vendor", new HashSet<string> { "VendorItemArrow" }),
        new("Vendor", "VendorItemFood", new HashSet<string> { "Ingestible", "Ingredient" }, "Vendor"),
        new("Vendor", "VendorItemDrink", ItemTypes.Ingestible, "Vendor"),
        new("Vendor", "VendorItem", new HashSet<string> { "Ingestible" }, "Vendor", new HashSet<string> { "VendorItemPotion", "VendorItemPoison" }),
        new("Vendor", "VendorItem", new HashSet<string> { "Ingredient" }, "Vendor", new HashSet<string> { "VendorItemIngredient" }),
        new("Vendor", "VendorItem", new HashSet<string> { "Book", "Scroll" }, "Vendor",
            new HashSet<string> { "VendorItemBook", "VendorItemSpellTome", "VendorItemRecipe", "VendorItemScroll" }),
        new("Vendor", "VendorItem", new HashSet<string> { "SoulGem" }, "Vendor", new HashSet<string> { "VendorItemSoulGem" }),
        new("Vendor", "VendorItem", new HashSet<string> { "Key" }, "Vendor", new HashSet<string> { "VendorItemKey" }),
        new("Vendor", "VendorItem", new HashSet<string> { "MiscItem", "Light" }, "Vendor"),
        new("Vendor", "Vendor", ItemTypes.Inventory, Only: new HashSet<string> { "VendorNoSale" }),
        new("Other", "", ItemTypes.ArmorAndWeapon, Only: new HashSet<string> { "DaedricArtifact", "MagicDisallowEnchanting" }),
        new("Follower gift", "Gift", new HashSet<string> { "Book", "Ingredient", "Ingestible", "MiscItem" }),
        new("Hearthfire category", "BYOHHouseCraftingCategory", new HashSet<string> { "MiscItem" }),
        new("Location type", "LocType", ItemTypes.Location),
        new("Location set", "LocSet", ItemTypes.Location, "LocationSet"),
        new("Actor type", "ActorType", ItemTypes.Actor),
        new("Job", "Job", new HashSet<string> { "Npc" }),
        new("Immunity", "Immune", ItemTypes.Actor),
        new("Immunity", "MagicNo", ItemTypes.Actor),
        new("Immunity", "", ItemTypes.Actor, Only: new HashSet<string> { "NoSoulTrap", "NoDetectLife", "NoDecapitate" }),
        new("Alchemy effect", "MagicAlch", ItemTypes.MagicEffect),
        new("Enchantment effect", "MagicEnch", ItemTypes.MagicEffect),
        new("Magic effect", "MagicDamage", ItemTypes.MagicEffect),
        new("Magic effect", "MagicSchool", ItemTypes.MagicEffect),
        new("Magic effect", "MagicSummon", ItemTypes.MagicEffect),
        new("Furniture", "Furniture", Furniture),
        new("Workbench", "Crafting", Furniture),
        new("Workbench", "DLC1Crafting", Furniture),
        new("Workbench", "DLC2Crafting", Furniture),
        new("Workbench", "isBlacksmith", Furniture),
    ];

    /// <summary>Categories rarely changed: keywords that set how the game treats a record rather than describe it.</summary>
    public static readonly IReadOnlySet<string> Advanced = new HashSet<string> { "Furniture", "Workbench" };
}
