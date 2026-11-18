// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

internal static class Fallout4Families
{
    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new("Object type", "ObjectType", ItemTypes.Inventory, "ObjectType"),
        new("Armor type", "ArmorType", ItemTypes.Armor, "ArmorType", new HashSet<string> { "ArmorTypeHat", "ArmorTypeHelmet", "ArmorTypePower" }),
        new("Body part", "ArmorBodyPart", ItemTypes.Armor),
        new("Weapon type", "WeaponType", ItemTypes.Weapon),
        new("Mod association", "ma_", ItemTypes.ArmorAndWeapon, OfficialTag: true, KeywordType: "ModAssociation"),
        new("Instance naming", "dn_", ItemTypes.ArmorWeaponAndMods, OfficialTag: true),
        new("Quickkey", "Quickkey", ItemTypes.Weapon, "Quickkey"),
        new("VATS", "VATSWeapon", ItemTypes.Weapon),
        new("Mod skill", "modskill_", ItemTypes.Weapon),
        new("Power armor", "usePowerArmorFrame", ItemTypes.Armor, OfficialTag: true),
        new("Power armor", "", ItemTypes.Armor, Only: new HashSet<string> { "isPowerArmorFrame" }),
        new("Survival", "HC_", ItemTypes.Ingestible),
        new("Addiction", "AddictionKeyword", ItemTypes.Ingestible),
        new("Companion reaction", "CA_ObjType_", ItemTypes.Inventory),
        new("Other", "", ItemTypes.InventoryAndMods, Only: new HashSet<string> { "FeaturedItem", "UnscrappableObject" }),
        new("Other", "", ItemTypes.ArmorAndWeapon, Only: new HashSet<string> { "playerCannotEquip", "NoRicochet" }),
        new("Other", "", ItemTypes.Armor, Only: new HashSet<string> { "AnimHelmetCoversMouth" }),
        new("Location type", "LocType", ItemTypes.Location),
        new("Location set", "LocSet", ItemTypes.Location, "LocationSet"),
        new("Location encounter", "LocEnc", ItemTypes.Location),
        new("Actor type", "ActorType", ItemTypes.Actor),
        new("Animations", "Anims", ItemTypes.Weapon, OfficialTag: true),
        new("Sound", "s_", ItemTypes.Weapon, OfficialTag: true, KeywordType: "Sound"),
    ];

    /// <summary>Categories rarely changed: instance naming, and keywords that set how the game treats a record rather than describe it.</summary>
    public static readonly IReadOnlySet<string> Advanced = new HashSet<string> { "Instance naming", "Animations", "Sound" };
}
