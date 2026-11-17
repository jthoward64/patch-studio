// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

internal static class SkyrimFamilies
{
    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new("Weight class", "Armor", ItemTypes.Armor, "WeightClass", new HashSet<string> { "ArmorHeavy", "ArmorLight", "ArmorClothing" }),
        new("Slot", "", ItemTypes.Armor, "Slot", new HashSet<string>
        {
            "ArmorCuirass", "ArmorHelmet", "ArmorGauntlets", "ArmorBoots", "ArmorShield",
            "ClothingBody", "ClothingHead", "ClothingHands", "ClothingFeet",
        }),
        new("Armor material", "ArmorMaterial", ItemTypes.Armor, "ArmorMaterial"),
        new("Armor material", "DLC1ArmorMaterial", ItemTypes.Armor, "ArmorMaterial"),
        new("Armor material", "DLC2ArmorMaterial", ItemTypes.Armor, "ArmorMaterial"),
        new("Clothing quality", "Clothing", ItemTypes.Armor, "ClothingQuality", new HashSet<string> { "ClothingRich", "ClothingPoor" }),
        new("Jewelry and accessories", "", ItemTypes.Armor, Only: new HashSet<string> { "ArmorJewelry", "JewelryExpensive" }),
        new("Jewelry and accessories", "Clothing", ItemTypes.Armor),
        new("Weapon material", "WeapMaterial", ItemTypes.Weapon, "WeaponMaterial"),
        new("Weapon material", "DLC1WeapMaterial", ItemTypes.Weapon, "WeaponMaterial"),
        new("Weapon material", "DLC2WeapMaterial", ItemTypes.Weapon, "WeaponMaterial"),
        new("Weapon type", "WeapType", ItemTypes.Weapon, "WeaponType"),
        new("Survival", "Survival_Armor", ItemTypes.Armor, "Warmth", new HashSet<string> { "Survival_ArmorWarm", "Survival_ArmorCold" }),
        new("Survival", "Survival_", ItemTypes.Armor, Only: new HashSet<string> { "Survival_BodyAndHead" }),
        new("Vendor", "VendorItem", ItemTypes.Inventory, "Vendor"),
        new("Vendor", "Vendor", ItemTypes.Inventory, Only: new HashSet<string> { "VendorNoSale" }),
        new("Other", "", ItemTypes.ArmorAndWeapon, Only: new HashSet<string> { "DaedricArtifact", "MagicDisallowEnchanting" }),
    ];
}
