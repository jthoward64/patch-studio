// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>
/// Weapon and shield types beyond the game's: Keyword Compatibility Framework's, which its KID file gives by form, then the mods' own
/// keywords of the same editor IDs it stands in for.
/// </summary>
internal static class WeaponTypes
{
    private static readonly IReadOnlySet<string> Kcf = Plugins.Of("kcf.esm");

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new(Strings.CategoryWeaponTypes, "WeapType", ItemTypes.Weapon, Plugins: Kcf, Group: "KCF", GroupName: "Keyword Compatibility Framework"),
        new(Strings.CategoryWeaponTypes, "WeapType", ItemTypes.Weapon, Plugins: Plugins.Of("SkyrimSpearMechanic.esp"), Group: "SSM", GroupName: "Skyrim Spear Mechanic"),
        new(Strings.CategoryWeaponTypes, "WeapType", ItemTypes.Weapon, Plugins: Plugins.Of("NewArmoury.esp"), Group: "NewArmoury", GroupName: "New Armoury"),
        new(Strings.CategoryWeaponTypes, "WeapType", ItemTypes.Weapon, Plugins: Plugins.Of("TwinbladesOfSkyrim.esp", "Nicos Twinblades.esp"), Group: "Twinblades"),
        new(Strings.CategoryShieldTypes, "Armor", ItemTypes.Armor, Only: new HashSet<string> { "ArmorShieldLarge" }, Plugins: Kcf, Group: "KCF", GroupName: "Keyword Compatibility Framework"),
        new(Strings.CategoryShieldTypes, "Armor", ItemTypes.Armor, Plugins: Plugins.Of("Ultra Shields.esp"), Group: "UltraShields", GroupName: "Ultra Shields"),
    ];
}
