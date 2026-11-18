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
        new("Instance naming", "dn_", ItemTypes.ArmorAndWeapon, OfficialTag: true),
        new("Survival", "HC_", ItemTypes.Ingestible),
        new("Other", "", ItemTypes.Inventory, Only: new HashSet<string> { "FeaturedItem" }),
        new("Location type", "LocType", ItemTypes.Location),
        new("Location set", "LocSet", ItemTypes.Location, "LocationSet"),
        new("Location encounter", "LocEnc", ItemTypes.Location),
        new("Actor type", "ActorType", ItemTypes.Actor),
    ];
}
