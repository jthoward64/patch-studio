// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

internal static class Fallout4Families
{
    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new("Object type", "ObjectType", ItemTypes.Inventory, "ObjectType"),
        new("Armor type", "ArmorType", ItemTypes.Armor),
        new("Body part", "ArmorBodyPart", ItemTypes.Armor),
        new("Weapon type", "WeaponType", ItemTypes.Weapon),
        new("Mod association", "ma_", ItemTypes.ArmorAndWeapon),
        new("Instance naming", "dn_", ItemTypes.ArmorAndWeapon),
        new("Survival", "HC_", ItemTypes.Ingestible),
        new("Other", "", ItemTypes.Inventory, Only: new HashSet<string> { "FeaturedItem" }),
    ];
}
