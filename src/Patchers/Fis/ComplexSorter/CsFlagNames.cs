// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>The names xEdit gives Fallout 4's flags by bit, and its enums' by value.</summary>
internal static class CsFlagNames
{
    private const int Bits = 32;

    public static readonly IReadOnlyList<string> Biped =
    [
        "30 - Hair Top", "31 - Hair Long", "32 - FaceGen Head", "33 - BODY", "34 - L Hand", "35 - R Hand", "36 - [U] Torso", "37 - [U] L Arm",
        "38 - [U] R Arm", "39 - [U] L Leg", "40 - [U] R Leg", "41 - [A] Torso", "42 - [A] L Arm", "43 - [A] R Arm", "44 - [A] L Leg",
        "45 - [A] R Leg", "46 - Headband", "47 - Eyes", "48 - Beard", "49 - Mouth", "50 - Neck", "51 - Ring", "52 - Scalp", "53 - Decapitation",
        "54 - Unnamed", "55 - Unnamed", "56 - Unnamed", "57 - Unnamed", "58 - Unnamed", "59 - Shield", "60 - Pipboy", "61 - FX",
    ];

    /// <summary>The first person flags <c>BPNotFace:flagsCount</c> leaves out.</summary>
    public static readonly IReadOnlySet<string> Face = new HashSet<string>(
        ["30 - Hair Top", "31 - Hair Long", "32 - FaceGen Head", "46 - Headband", "47 - Eyes", "48 - Beard", "49 - Mouth", "50 - Neck", "52 - Scalp"], StringComparer.Ordinal);

    public static readonly IReadOnlyList<string> Ammunition = ["Ignores Normal Weapon Resistance", "Non-Playable", "Has Count Based 3D"];

    public static readonly IReadOnlyList<string> Weapon =
    [
        "Player Only", "NPCs Use Ammo", "No Jam After Reload", "Charging Reload", "Minor Crime", "Fixed Range", "Not Used In Normal Combat", "Unknown 8",
        "Crit Effect - on Death", "Charging Attack", "Unknown 11", "Hold Input To Power", "Non Hostile", "Bound Weapon", "Ignores Normal Weapon Resistance",
        "Automatic", "Repeatable Single Fire", "Can't Drop", "Hide Backpack", "Embedded Weapon", "Not Playable", "Has Scope", "Bolt Action",
        "Secondary Weapon", "Disable Shells", "Unknown 26", "Unknown 27", "Unknown 28", "Unknown 29", "Unknown 30", "Unknown 31", "Unknown 32",
    ];

    public static readonly IReadOnlyList<string> AnimationTypes =
        ["HandToHandMelee", "OneHandSword", "OneHandDagger", "OneHandAxe", "OneHandMace", "TwoHandSword", "TwoHandAxe", "Bow", "Staff", "Gun", "Grenade", "Mine"];

    public static readonly IReadOnlyList<string> QuestTypes =
    [
        "None", "Main Quest", "Brotherhood of Steel", "Institute", "Minutemen", "Railroad", "Miscellaneous", "Side Quests", "DLC01", "DLC02", "DLC03", "DLC04",
        "DLC05", "DLC06", "DLC07",
    ];

    /// <summary>A record type's header flags: its own names, the rest <c>Unknown</c> and the bit.</summary>
    public static IReadOnlyList<string> Record(string signature)
    {
        var own = signature switch
        {
            "ALCH" => new Dictionary<int, string> { [29] = "Medicine" },
            "AMMO" => new Dictionary<int, string> { [2] = "Non-Playable" },
            "ARMO" => new Dictionary<int, string> { [2] = "Non-Playable", [6] = "Shield" },
            "KEYM" => new Dictionary<int, string> { [11] = "Calc Value From Components", [13] = "Pack-In Use Only" },
            "MISC" => new Dictionary<int, string> { [11] = "Calc From Components", [13] = "Pack-In Use Only" },
            "OMOD" => new Dictionary<int, string> { [4] = "Legendary Mod", [7] = "Mod Collection" },
            "WEAP" => new Dictionary<int, string> { [2] = "Non-Playable", [30] = "High-Res 1st Person Only" },
            _ => [],
        };
        return [.. Enumerable.Range(0, Bits).Select(b => own.GetValueOrDefault(b) ?? ("Unknown " + b.ToString(CultureInfo.InvariantCulture)))];
    }
}
