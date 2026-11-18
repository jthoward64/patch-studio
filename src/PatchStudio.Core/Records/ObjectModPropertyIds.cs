// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records;

/// <summary>Fallout 4 object mod property names, the game's ids for them, which Mutagen's property enums hold as their values, and the functions each kind of value takes.</summary>
public static class ObjectModPropertyIds
{
    /// <param name="recordType">The mod's type: <c>WeaponModification</c>, <c>ArmorModification</c> or <c>NpcModification</c>.</param>
    /// <returns>The property names the mod type takes; empty for other types.</returns>
    public static IReadOnlyList<string> Names(string recordType) => Type(recordType) is { } type ? Enum.GetNames(type) : [];

    /// <summary>The functions a kind of value takes.</summary>
    public static IReadOnlyList<ObjectModFunction> Functions(ObjectModValueType type) => type switch
    {
        ObjectModValueType.Bool => [ObjectModFunction.Set, ObjectModFunction.And, ObjectModFunction.Or],
        ObjectModValueType.Enum => [ObjectModFunction.Set],
        ObjectModValueType.FormInt => [ObjectModFunction.Set, ObjectModFunction.Add, ObjectModFunction.Remove],
        _ => [ObjectModFunction.Set, ObjectModFunction.Add, ObjectModFunction.MultAndAdd],
    };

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
