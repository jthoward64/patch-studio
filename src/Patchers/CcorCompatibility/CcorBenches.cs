// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 kryptopyr
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Compatibility Script v2_4.pas

namespace PatchStudio.Patchers.CcorCompatibility;

/// <summary>What the script adds to a recipe at the forge, the smelter and the tanning rack.</summary>
internal static class CcorBenches
{
    // a recipe some mod or CCOR itself already ties to a toggle, or a breakdown or learning one, is left without the mod supported global
    private static readonly string[] Toggled =
    [
        "CCO_MODSupported", "CCO_OptionBreakdownEquipmentatSmelter", "CCO_OptionBreakdownEquipmentatTanningRack", "CCO_CCOAddedRecipes", "CCO_DisableIfCCOisInstalled",
        "CCO_VanillaRecipe", "CCO_DLCDawnguard", "CCO_DLCHearthfire", "CCO_DLCDragonborn", "CCO_MODStealthSkillsRebalanced", "CCO_MODImmersiveArmors",
        "CCO_MODImmersiveWeapons", "CCO_MODJaysusSwords", "CCO_MODHeavyArmory", "CCO_MODJewelCraft", "CCO_MODBandoliers", "CCO_MODBookofSilence",
    ];

    private static readonly string[] ToggledAfter = ["CCO_MODWinterIsComing", "CCO_MODCloaks", "CCO_MODImmersiveJewelry", "CACO_CACOAddedRecipes", "CCO_OptionCraftingMenuOptions"];

    /// <param name="item">What the recipe makes.</param>
    /// <param name="pass">The recipe's conditions so far.</param>
    /// <param name="skyforge">Whether the recipe is made at the Skyforge.</param>
    public static void Forge(CcorItem item, CcorPass pass, bool skyforge)
    {
        CcorKinds.Ammunition(item, pass);
        var jewelry = CcorKinds.Jewelry(item);
        CcorKinds.ArmorWeight(item, pass, jewelry);
        CcorKinds.JewelryKind(item, pass, jewelry);
        CcorKinds.ClothingKind(item, pass, jewelry);
        CcorKinds.ArmorPiece(item, pass, jewelry);
        CcorKinds.MiscItem(item, pass);
        CcorKinds.Weapon(item, pass);
        CcorBranch.Run(CcorChains.ForgeStyles, CcorChains.StyleOtherwise, item, pass);
        CcorBranch.Run(CcorChains.ForgeMaterials, CcorChains.MaterialOtherwise, item, pass);
        if (skyforge && pass.NotHas("CCO_CategoryForgeMaterialOR_Skyforge"))
        {
            pass.SkyforgeOnly();
        }
        if (Untoggled(pass, "CCO_MODCampfire") && !item.E("MenuOption") && !pass.E("Breakdown") && !pass.E("Learn"))
        {
            pass.Supported();
        }
    }

    public static void Smelter(CcorItem item, CcorPass pass)
    {
        Breakdown(pass, "CCO_OptionBreakdownEquipmentatSmelter");
        CcorBranch.Run(CcorChains.SmelterCategories, CcorChains.SmelterOtherwise, item, pass);
    }

    public static void TanningRack(CcorItem item, CcorPass pass)
    {
        Breakdown(pass, "CCO_OptionBreakdownEquipmentatTanningRack");
        CcorKinds.MiscItem(item, pass);
        var jewelry = CcorKinds.Jewelry(item);
        CcorKinds.ArmorWeight(item, pass, jewelry);
        CcorKinds.ClothingKind(item, pass, jewelry);
        CcorKinds.ArmorPiece(item, pass, jewelry);
        CcorBranch.Run(CcorChains.TanRackCategories, CcorChains.TanRackOtherwise, item, pass);
        if (Untoggled(pass, "CCO_MODFrostfall") && !item.F("Fur Plate") && !pass.E("Breakdown") && !pass.E("Learn"))
        {
            pass.Supported();
        }
    }

    // a breakdown recipe with ingredients is tied to the option breaking equipment down there
    private static void Breakdown(CcorPass pass, string option)
    {
        if (pass.Recipe.Ingredients is { Count: > 0 } && pass.NotHas(option) && pass.E("Breakdown"))
        {
            pass.Global(option);
        }
    }

    // the forge's list names Campfire where the tanning rack's names Frostfall
    private static bool Untoggled(CcorPass pass, string survival) => Toggled.Append(survival).Concat(ToggledAfter).All(pass.NotHas);
}
