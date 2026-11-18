// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Core.Records;

/// <summary>Fallout 4 object mod property names and the game's ids for them, which Mutagen's property enums hold as their values.</summary>
public static class ObjectModPropertyIds
{
    /// <returns>The id; null for a name the mod type does not take.</returns>
    public static int? Id(string recordType, string name) =>
        Type(recordType) is { } type && Enum.TryParse(type, name, out var value) ? Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture) : null;

    /// <returns>The name; null for an id the mod type does not have.</returns>
    public static string? Name(string recordType, int id) => Type(recordType) is { } type ? Enum.GetName(type, id) : null;

    private static Type? Type(string recordType) => recordType switch
    {
        "WeaponModification" => typeof(Weapon.Property),
        "ArmorModification" => typeof(Armor.Property),
        "NpcModification" => typeof(Npc.Property),
        _ => null,
    };
}
