// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Localization;

/// <summary>Trait help and notes still in English only: take a key off once every language has it, and add none.</summary>
internal static class AwaitingTranslation
{
    private static readonly Dictionary<string, string[]> Keys = new(StringComparer.Ordinal)
    {
        ["InventoryInjector"] =
        [
            "Help",
        ],
        ["KeywordPacks"] =
        [
            "HelpOcf", "HelpWaccf", "HelpSexLab", "HelpHeels", "HelpBoobies", "HelpHelmetToggle", "HelpWeaponTypes", "HelpShieldTypes",
            "HelpEatingAnimations", "HelpDlh", "HelpFpi", "HelpIi", "HelpIaf",
        ],
        ["OutfitKeywords"] =
        [
            "HelpModesty", "HelpModestyWithAnd", "HelpAnd", "HelpAndMale", "HelpAndWithBare", "HelpAndCurtain", "HelpAndMiniskirt",
            "HelpAndFlashRisk", "HelpOrf", "HelpSla", "HelpLicenses", "HelpBare", "HelpCaekd", "NoteAndMicroskirt",
        ],
        ["Sakr"] =
        [
            "NoteArmorTopFull", "NoteArmorTopBreast", "NoteArmorTopLewd", "NoteArmorBottomFull", "NoteArmorBottomButt", "NoteArmorBottomLewd",
            "NotePantyNormal", "NotePantyThong", "NotePantyGString", "NoteBraNormal", "NoteBraBikini", "NoteBraMicroBikini", "NotePantsLong",
            "NotePantsShorts", "NotePantsHotPants", "NotePantsThong", "NoteSkirtLong", "NoteSkirtShort", "NoteSkirtMini", "NoteSkirtMicro",
            "NoteTopFull", "NoteTopCleavage", "NoteTopLowCutCleavage", "NoteTopTagTankTop", "NoteTopTagCropTop", "NoteTopTagHalterTop",
            "NoteTopTagSideBoob", "NoteStockingsLong", "NoteStockingsTagShiny", "NoteShoesHighHeels", "NoteShoesKillerHeels", "NoteTagSheer",
            "NoteTagTight", "Help", "HelpArmor", "HelpUnderwear", "HelpOuterWear", "HelpSkirt", "HelpAccessory",
        ],
        ["Tng"] =
        [
            "Help",
        ],
        ["Vanilla"] =
        [
            "HelpCraftedAt", "HelpSkyrimWeightClass", "HelpSkyrimSlot", "HelpSkyrimArmorMaterial", "HelpSkyrimClothingQuality", "HelpSkyrimJewelry",
            "HelpSkyrimWeaponMaterial", "HelpSkyrimWeaponType", "HelpSkyrimFistsPerk", "HelpSkyrimSurvival", "HelpSkyrimVendor", "HelpSkyrimLocation",
            "HelpSkyrimActorType", "HelpSkyrimJob", "HelpSkyrimImmunity", "HelpSkyrimFurniture", "HelpSkyrimWorkbench", "NoteDaedricArtifact",
            "NoteMagicDisallowEnchanting", "NoteVendorNoSale", "HelpFallout4ObjectType", "HelpFallout4ArmorType", "HelpFallout4BodyPart",
            "HelpFallout4WeaponType", "HelpFallout4ModAssociation", "HelpFallout4InstanceNaming", "HelpFallout4Vats", "HelpFallout4Survival",
            "HelpFallout4Addiction", "HelpFallout4CompanionReaction", "HelpFallout4Location", "HelpFallout4ActorType", "NoteFeaturedItem",
            "NoteUnscrappableObject", "NotePlayerCannotEquip", "NoteNoRicochet", "NoteAnimHelmetCoversMouth",
        ],
    };

    /// <returns>The keys of a project's resource file that wait.</returns>
    /// <param name="project">The name of the folder the file is in.</param>
    public static string[] Of(string project) => Keys.GetValueOrDefault(project) ?? [];
}
