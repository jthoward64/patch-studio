// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

internal static class Fallout4Families
{
    private static readonly Dictionary<string, KeywordNote> OtherNotes = new(StringComparer.Ordinal)
    {
        ["FeaturedItem"] = new(null, Strings.NoteFeaturedItem),
        ["UnscrappableObject"] = new(null, Strings.NoteUnscrappableObject),
        ["playerCannotEquip"] = new(null, Strings.NotePlayerCannotEquip),
        ["NoRicochet"] = new(null, Strings.NoteNoRicochet),
        ["AnimHelmetCoversMouth"] = new(null, Strings.NoteAnimHelmetCoversMouth),
    };

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new(Strings.CategoryObjectType, "ObjectType", ItemTypes.Inventory, "ObjectType"),
        new(Strings.CategoryArmorType, "ArmorType", ItemTypes.Armor, "ArmorType", new HashSet<string> { "ArmorTypeHat", "ArmorTypeHelmet", "ArmorTypePower" }),
        new(Strings.CategoryBodyPart, "ArmorBodyPart", ItemTypes.Armor),
        new(Strings.CategoryWeaponType, "WeaponType", ItemTypes.Weapon),
        new(Strings.CategoryModAssociation, "ma_", ItemTypes.ArmorAndWeapon, OfficialTag: true, KeywordType: "ModAssociation"),
        new(Strings.CategoryInstanceNaming, "dn_", ItemTypes.ArmorWeaponAndMods, OfficialTag: true),
        new(Strings.CategoryQuickkey, "Quickkey", ItemTypes.Weapon, "Quickkey"),
        new(Strings.CategoryVATS, "VATSWeapon", ItemTypes.Weapon),
        new(Strings.CategoryModSkill, "modskill_", ItemTypes.Weapon),
        new(Strings.CategoryPowerArmor, "usePowerArmorFrame", ItemTypes.Armor, OfficialTag: true),
        new(Strings.CategoryPowerArmor, "", ItemTypes.Armor, Only: new HashSet<string> { "isPowerArmorFrame" }),
        new(Strings.CategorySurvival, "HC_", ItemTypes.Ingestible),
        new(Strings.CategoryAddiction, "AddictionKeyword", ItemTypes.Ingestible),
        new(Strings.CategoryCompanionReaction, "CA_ObjType_", ItemTypes.Inventory),
        new(Strings.CategoryOther, "", ItemTypes.InventoryAndMods, Only: new HashSet<string> { "FeaturedItem", "UnscrappableObject" }, Notes: OtherNotes),
        new(Strings.CategoryOther, "", ItemTypes.ArmorAndWeapon, Only: new HashSet<string> { "playerCannotEquip", "NoRicochet" }, Notes: OtherNotes),
        new(Strings.CategoryOther, "", ItemTypes.Armor, Only: new HashSet<string> { "AnimHelmetCoversMouth" }, Notes: OtherNotes),
        new(Strings.CategoryLocationType, "LocType", ItemTypes.Location),
        new(Strings.CategoryLocationSet, "LocSet", ItemTypes.Location, "LocationSet"),
        new(Strings.CategoryLocationEncounter, "LocEnc", ItemTypes.Location),
        new(Strings.CategoryActorType, "ActorType", ItemTypes.Actor),
        new(Strings.CategoryAnimations, "Anims", ItemTypes.Weapon, OfficialTag: true),
        new(Strings.CategorySound, "s_", ItemTypes.Weapon, OfficialTag: true, KeywordType: "Sound"),
    ];

    /// <summary>What a category's keywords do in game, by category.</summary>
    public static readonly IReadOnlyDictionary<string, string> Help = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Strings.CategoryObjectType] = Strings.HelpFallout4ObjectType,
        [Strings.CategoryArmorType] = Strings.HelpFallout4ArmorType,
        [Strings.CategoryBodyPart] = Strings.HelpFallout4BodyPart,
        [Strings.CategoryWeaponType] = Strings.HelpFallout4WeaponType,
        [Strings.CategoryModAssociation] = Strings.HelpFallout4ModAssociation,
        [Strings.CategoryInstanceNaming] = Strings.HelpFallout4InstanceNaming,
        [Strings.CategoryVATS] = Strings.HelpFallout4Vats,
        [Strings.CategorySurvival] = Strings.HelpFallout4Survival,
        [Strings.CategoryAddiction] = Strings.HelpFallout4Addiction,
        [Strings.CategoryCompanionReaction] = Strings.HelpFallout4CompanionReaction,
        [Strings.CategoryLocationType] = Strings.HelpFallout4Location,
        [Strings.CategoryLocationSet] = Strings.HelpFallout4Location,
        [Strings.CategoryLocationEncounter] = Strings.HelpFallout4Location,
        [Strings.CategoryActorType] = Strings.HelpFallout4ActorType,
    };

    /// <summary>Categories rarely changed: instance naming, and keywords that set how the game treats a record rather than describe it.</summary>
    public static readonly IReadOnlySet<string> Advanced = new HashSet<string> { Strings.CategoryInstanceNaming, Strings.CategoryAnimations, Strings.CategorySound };
}
