// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Records;

/// <summary>The kind of armor or weapon a record is, such as heavy armor or a bow.</summary>
public static class ItemTypes
{
    // keyed by the member names of Mutagen's armor type and weapon animation type enums in both games
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["LightArmor"] = "Light armor",
        ["HeavyArmor"] = "Heavy armor",
        ["Clothing"] = "Clothing",
        ["HandToHand"] = "Hand to hand",
        ["HandToHandMelee"] = "Hand to hand",
        ["OneHandSword"] = "One-handed sword",
        ["OneHandDagger"] = "Dagger",
        ["OneHandAxe"] = "One-handed axe",
        ["OneHandMace"] = "One-handed mace",
        ["TwoHandSword"] = "Two-handed sword",
        ["TwoHandAxe"] = "Two-handed axe",
        ["Bow"] = "Bow",
        ["Staff"] = "Staff",
        ["Crossbow"] = "Crossbow",
        ["Gun"] = "Gun",
        ["Grenade"] = "Grenade",
        ["Mine"] = "Mine",
    };

    /// <summary>Whether records with this Mutagen getter interface have a type.</summary>
    public static bool On(Type getter) =>
        getter == typeof(Skyrim.IArmorGetter) || getter == typeof(Skyrim.IWeaponGetter) || getter == typeof(Fallout4.IWeaponGetter);

    /// <returns>What the game calls the enum member, or its name when it is not known.</returns>
    public static string Name(Enum type) => Names.GetValueOrDefault(type.ToString(), type.ToString());
}
