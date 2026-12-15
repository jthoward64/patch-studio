// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 kryptopyr
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Compatibility Script v2_4.pas

namespace PatchStudio.Patchers.CcorCompatibility;

/// <summary>The script's blocks giving an item its kind of recipe: ammunition, armor weight, jewelry, clothing, armor piece, misc item and weapon.</summary>
internal static class CcorKinds
{
    private const string Armor = "Armor";

    /// <summary>Whether the item is jewelry, as the forge and tanning rack read it.</summary>
    public static bool Jewelry(CcorItem item) =>
        item.Is(Armor) && (item.K("ArmorJewelry") || item.K("ClothingCirclet") || item.K("ClothingNecklace") || item.K("ClothingRing") || item.K("JewelryExpensive"));

    public static void Ammunition(CcorItem item, CcorPass pass)
    {
        if (!item.Is("Ammunition"))
        {
            return;
        }
        Give(pass, item.E("arrow") ? "CCO_WeapAmmoArrowRecipes" : item.E("bolt") ? "CCO_WeapAmmoBoltRecipes" : "CCO_WeapAmmoOtherRecipes");
    }

    public static void ArmorWeight(CcorItem item, CcorPass pass, bool jewelry)
    {
        if (!item.Is(Armor) || jewelry || !pass.NotHas("CCO_OptionCraftingMenuOptions"))
        {
            return;
        }
        if (item.ArmorType == "Clothing" || item.K("ArmorClothing"))
        {
            Give(pass, "CCO_ArmorClothingRecipes");
        }
        else if (item.ArmorType == "Heavy Armor" || item.K("ArmorHeavy"))
        {
            Give(pass, "CCO_ArmorHeavyRecipes");
        }
        else if (item.ArmorType == "Light Armor" || item.K("ArmorLight"))
        {
            Give(pass, "CCO_ArmorLightRecipes");
        }
    }

    public static void JewelryKind(CcorItem item, CcorPass pass, bool jewelry)
    {
        if (!item.Is(Armor) || !jewelry)
        {
            return;
        }
        Give(pass,
            Cloak(item) && !item.F("Stormcloak") ? "CCO_ClothingCloakRecipes"
            : item.F("Bracelet") || item.F("Bangle") ? "CCO_JewelryBraceletRecipes"
            : item.F("Earring") ? "CCO_JewelryEarringRecipes"
            : item.K("ClothingCirclet") ? "CCO_JewelryCircletRecipes"
            : item.K("ClothingNecklace") || item.F("Necklace") || item.F("Amulet") || item.F("Choker") || item.F("Torc") ? "CCO_JewelryNecklaceRecipes"
            : item.K("ClothingRing") ? "CCO_JewelryRingRecipes"
            : "CCO_JewelryOtherRecipes");
    }

    public static void ClothingKind(CcorItem item, CcorPass pass, bool jewelry)
    {
        if (!item.Is(Armor) || jewelry || item.E("MenuOption") || item.ArmorType != "Clothing")
        {
            return;
        }
        Give(pass,
            Cloak(item) ? "CCO_ClothingCloakRecipes"
            : item.K("WAF_ClothingPouch") || item.F("Backpack") || item.F("Bandolier") || item.F("Bag") || item.F("Pouch") || item.F("Satchel") ? "CCO_ClothingPouchRecipes"
            : item.K("WAF_ClothingAccessories") ? "CCO_ClothingMiscAccessories"
            : item.K("ClothingBody") ? "CCO_ClothingRobeRecipes"
            : item.K("ClothingFeet") ? "CCO_ClothingBootRecipes"
            : item.K("ClothingHands") ? "CCO_ClothingGlovesRecipes"
            : item.K("ClothingHead") ? "CCO_ClothingHoodRecipes"
            : "CCO_ClothingMiscAccessories");
    }

    public static void ArmorPiece(CcorItem item, CcorPass pass, bool jewelry)
    {
        if (!item.Is(Armor) || jewelry || item.ArmorType == "Clothing")
        {
            return;
        }
        Give(pass,
            item.K("ArmorBoots") ? "CCO_ArmorBootRecipes"
            : item.K("ArmorCuirass") && !item.E("MenuOption") ? "CCO_ArmorCuirassRecipes"
            : item.K("ArmorGauntlets") ? "CCO_ArmorGauntletRecipes"
            : item.K("ArmorHelmet") ? "CCO_ArmorHelmetRecipes"
            : item.K("ArmorShield") ? "CCO_ArmorShieldRecipes"
            : "CCO_ClothingMiscAccessories");
    }

    public static void MiscItem(CcorItem item, CcorPass pass)
    {
        if (!item.Is("MiscItem"))
        {
            return;
        }
        Give(pass,
            item.E("Gem") || item.E("Ingot") || item.E("Ore") || item.E("FurPlate") || item.E("Hide") || item.E("Leather") || item.K("BYOHHouseCraftingCategorySmithing")
                ? "CCO_MiscSuppliesRecipes"
            : item.K("BYOHHouseCraftingCategoryContainers") || item.K("BYOHHouseCraftingCategoryFurniture") || item.K("BYOHHouseCraftingCategoryShelf")
                || item.K("BYOHHouseCraftingCategoryWeaponRacks")
                ? "CCO_MiscDecorRecipes"
            : item.K("BYOHAdoptionToyKeyword") || item.K("BYOHAdoptionClothesKeyword") || item.K("GiftChildSpecial") || item.K("GiftUniversallyValuable") ? "CCO_MiscGiftRecipes"
            : item.K("WAF_ToolsMaterials") || item.F("Pickaxe") || item.F("Woodaxe") || item.F("Torch") || item.F("Tool") ? "CCO_MiscToolRecipes"
            : item.F("Tent") || item.F("Bed") || item.F("Camp") || item.K("WAF_MaterialSurvival") ? "CCO_MiscSurvivalRecipes"
            : "CCO_MiscOtherRecipes");
    }

    // the script's second long-handled test, for one-handed weapons, follows one with the same names and is never reached
    public static void Weapon(CcorItem item, CcorPass pass)
    {
        if (!item.Is("Weapon"))
        {
            return;
        }
        if (item.K("WeapTypeStaff") && !item.E("MenuOption"))
        {
            Give(pass, "CCO_WeapStaffRecipes");
        }
        else if (item.F("Throw") || item.E("Throw") || item.F("Grenade") || item.F("Bomb") || item.E("Grenade") || item.E("Bomb"))
        {
            Give(pass, "CCO_WeapOtherRangedRecipes");
        }
        else if (item.F("Staff") || item.F("Stave") || item.F("Spear") || item.F("Halberd") || item.F("Glaive") || item.F("Trident"))
        {
            if (item.K("WeapTypeGreatsword") || item.K("WeapTypeBattleaxe") || item.K("WeapTypeWarhammer"))
            {
                Give(pass, "CCO_WeapOther2HandRecipes");
            }
        }
        else
        {
            var kind = item.K("WeapTypeBattleaxe") && !item.E("MenuOption") ? "CCO_WeapBattleaxeRecipes"
                : item.F("Crossbow") ? "CCO_WeapCrossbowRecipes"
                : item.K("WeapTypeBow") ? "CCO_WeapBowRecipes"
                : item.K("WeapTypeDagger") ? "CCO_WeapDaggerRecipes"
                : item.K("WeapTypeGreatsword") ? "CCO_WeapGreatswordRecipes"
                : item.K("WeapTypeMace") ? "CCO_WeapMaceRecipes"
                : item.K("WeapTypeSword") ? "CCO_WeapSwordRecipes"
                : item.K("WeapTypeWarAxe") ? "CCO_WeapWarAxeRecipes"
                : item.K("WeapTypeWarhammer") ? "CCO_WeapWarhammerRecipes"
                : null;
            if (kind is not null)
            {
                Give(pass, kind);
            }
        }
    }

    private static bool Cloak(CcorItem item) => item.K("WAF_ClothingCloak") || item.E("cloak") || item.F("cloak") || item.F("cape");

    private static void Give(CcorPass pass, string global)
    {
        if (pass.NotHas(global))
        {
            pass.Global(global);
        }
    }
}
