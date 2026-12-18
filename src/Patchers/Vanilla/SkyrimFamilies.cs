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
        new(Strings.CategoryWeightClass, "Armor", ItemTypes.Armor, "WeightClass", new HashSet<string> { "ArmorHeavy", "ArmorLight", "ArmorClothing", "ArmorJewelry" }),
        new(Strings.CategorySlot, "", ItemTypes.Armor, "Slot", new HashSet<string>
        {
            "ArmorCuirass", "ArmorHelmet", "ArmorGauntlets", "ArmorBoots", "ArmorShield",
            "ClothingBody", "ClothingHead", "ClothingHands", "ClothingFeet",
        }),
        new(Strings.CategoryArmorMaterial, "ArmorMaterial", ItemTypes.Armor, "ArmorMaterial", OfficialTag: true),
        new(Strings.CategoryArmorMaterial, "DLC1ArmorMaterial", ItemTypes.Armor, "ArmorMaterial"),
        new(Strings.CategoryArmorMaterial, "DLC2ArmorMaterial", ItemTypes.Armor, "ArmorMaterial"),
        new(Strings.CategoryClothingQuality, "Clothing", ItemTypes.Armor, "ClothingQuality", new HashSet<string> { "ClothingRich", "ClothingPoor" }),
        new(Strings.CategoryJewelryAndAccessories, "", ItemTypes.Armor, Only: new HashSet<string> { "JewelryExpensive" }),
        new(Strings.CategoryJewelryAndAccessories, "Clothing", ItemTypes.Armor),
        new(Strings.CategoryWeaponMaterial, "WeapMaterial", WeaponAndAmmunition, "WeaponMaterial", OfficialTag: true),
        new(Strings.CategoryWeaponMaterial, "DLC1WeapMaterial", WeaponAndAmmunition, "WeaponMaterial"),
        new(Strings.CategoryWeaponMaterial, "DLC2WeaponMaterial", WeaponAndAmmunition, "WeaponMaterial"),
        new(Strings.CategoryWeaponType, "WeapType", ItemTypes.Weapon, "WeaponType"),
        new(Strings.CategoryFistsPerk, "PerkFists", ItemTypes.Armor, "FistsPerk"),
        new(Strings.CategorySurvival, "Survival_Armor", ItemTypes.Armor, "Warmth", new HashSet<string> { "Survival_ArmorWarm", "Survival_ArmorCold" }),
        new(Strings.CategorySurvival, "Survival_", ItemTypes.Armor, Only: new HashSet<string> { "Survival_BodyAndHead" }),
        // one vendor keyword per item, each offered on the records it is for
        new(Strings.CategoryVendor, "VendorItem", ItemTypes.Armor, "Vendor", new HashSet<string> { "VendorItemArmor", "VendorItemClothing", "VendorItemJewelry" }),
        new(Strings.CategoryVendor, "VendorItem", ItemTypes.Weapon, "Vendor", new HashSet<string> { "VendorItemWeapon", "VendorItemStaff" }),
        new(Strings.CategoryVendor, "VendorItem", new HashSet<string> { "Ammunition" }, "Vendor", new HashSet<string> { "VendorItemArrow" }),
        new(Strings.CategoryVendor, "VendorItemFood", new HashSet<string> { "Ingestible", "Ingredient" }, "Vendor"),
        new(Strings.CategoryVendor, "VendorItemDrink", ItemTypes.Ingestible, "Vendor"),
        new(Strings.CategoryVendor, "VendorItem", new HashSet<string> { "Ingestible" }, "Vendor", new HashSet<string> { "VendorItemPotion", "VendorItemPoison" }),
        new(Strings.CategoryVendor, "VendorItem", new HashSet<string> { "Ingredient" }, "Vendor", new HashSet<string> { "VendorItemIngredient" }),
        new(Strings.CategoryVendor, "VendorItem", new HashSet<string> { "Book", "Scroll" }, "Vendor",
            new HashSet<string> { "VendorItemSpellTome", "VendorItemRecipe", "VendorItemScroll" }),
        // the game keeps it beside a book's narrower one
        new(Strings.CategoryVendor, "VendorItem", new HashSet<string> { "Book", "Scroll" }, Only: new HashSet<string> { "VendorItemBook" }),
        new(Strings.CategoryVendor, "VendorItem", new HashSet<string> { "SoulGem" }, "Vendor", new HashSet<string> { "VendorItemSoulGem" }),
        new(Strings.CategoryVendor, "VendorItem", new HashSet<string> { "Key" }, "Vendor", new HashSet<string> { "VendorItemKey" }),
        new(Strings.CategoryVendor, "VendorItem", new HashSet<string> { "MiscItem", "Light" }, "Vendor"),
        new(Strings.CategoryVendor, "Vendor", ItemTypes.Inventory, Only: new HashSet<string> { "VendorNoSale" }, Description: Strings.NoteVendorNoSale),
        new(Strings.CategoryOther, "", ItemTypes.ArmorAndWeapon, Only: new HashSet<string> { "DaedricArtifact", "MagicDisallowEnchanting" }, Notes: new Dictionary<string, KeywordNote>
        {
            ["DaedricArtifact"] = new(null, Strings.NoteDaedricArtifact),
            ["MagicDisallowEnchanting"] = new(null, Strings.NoteMagicDisallowEnchanting),
        }),
        new(Strings.CategoryFollowerGift, "Gift", new HashSet<string> { "Book", "Ingredient", "Ingestible", "MiscItem" }),
        new(Strings.CategoryHearthfireCategory, "BYOHHouseCraftingCategory", new HashSet<string> { "MiscItem" }),
        new(Strings.CategoryLocationType, "LocType", ItemTypes.Location),
        new(Strings.CategoryLocationSet, "LocSet", ItemTypes.Location, "LocationSet"),
        new(Strings.CategoryActorType, "ActorType", ItemTypes.Actor),
        new(Strings.CategoryJob, "Job", new HashSet<string> { "Npc" }),
        new(Strings.CategoryImmunity, "Immune", ItemTypes.Actor),
        new(Strings.CategoryImmunity, "MagicNo", ItemTypes.Actor),
        new(Strings.CategoryImmunity, "", ItemTypes.Actor, Only: new HashSet<string> { "NoSoulTrap", "NoDetectLife", "NoDecapitate" }),
        new(Strings.CategoryAlchemyEffect, "MagicAlch", ItemTypes.MagicEffect),
        new(Strings.CategoryEnchantmentEffect, "MagicEnch", ItemTypes.MagicEffect),
        new(Strings.CategoryMagicEffect, "MagicDamage", ItemTypes.MagicEffect),
        new(Strings.CategoryMagicEffect, "MagicSchool", ItemTypes.MagicEffect),
        new(Strings.CategoryMagicEffect, "MagicSummon", ItemTypes.MagicEffect),
        new(Strings.CategoryFurniture, "Furniture", Furniture),
        new(Strings.CategoryWorkbench, "Crafting", Furniture),
        new(Strings.CategoryWorkbench, "DLC1Crafting", Furniture),
        new(Strings.CategoryWorkbench, "DLC2Crafting", Furniture),
        new(Strings.CategoryWorkbench, "isBlacksmith", Furniture),
    ];

    /// <summary>What a category's keywords do in game, by category.</summary>
    public static readonly IReadOnlyDictionary<string, string> Help = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Strings.CategoryWeightClass] = Strings.HelpSkyrimWeightClass,
        [Strings.CategorySlot] = Strings.HelpSkyrimSlot,
        [Strings.CategoryArmorMaterial] = Strings.HelpSkyrimArmorMaterial,
        [Strings.CategoryClothingQuality] = Strings.HelpSkyrimClothingQuality,
        [Strings.CategoryJewelryAndAccessories] = Strings.HelpSkyrimJewelry,
        [Strings.CategoryWeaponMaterial] = Strings.HelpSkyrimWeaponMaterial,
        [Strings.CategoryWeaponType] = Strings.HelpSkyrimWeaponType,
        [Strings.CategoryFistsPerk] = Strings.HelpSkyrimFistsPerk,
        [Strings.CategorySurvival] = Strings.HelpSkyrimSurvival,
        [Strings.CategoryVendor] = Strings.HelpSkyrimVendor,
        [Strings.CategoryLocationType] = Strings.HelpSkyrimLocation,
        [Strings.CategoryLocationSet] = Strings.HelpSkyrimLocation,
        [Strings.CategoryActorType] = Strings.HelpSkyrimActorType,
        [Strings.CategoryJob] = Strings.HelpSkyrimJob,
        [Strings.CategoryImmunity] = Strings.HelpSkyrimImmunity,
        [Strings.CategoryFurniture] = Strings.HelpSkyrimFurniture,
        [Strings.CategoryWorkbench] = Strings.HelpSkyrimWorkbench,
    };

    /// <summary>Categories rarely changed: keywords that set how the game treats a record rather than describe it.</summary>
    public static readonly IReadOnlySet<string> Advanced = new HashSet<string> { Strings.CategoryFurniture, Strings.CategoryWorkbench };
}
