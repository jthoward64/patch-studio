// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis;

/// <summary>What FIS's own categories leave out: pairs of tag lists, and tags meaning nothing more specific.</summary>
internal static class FisOverlay
{
    /// <summary>Taggroups split into a pair of lists filling the two tag slots; their tags appear in no other taggroup.</summary>
    public static readonly IReadOnlyDictionary<string, FisPair> Pairs = new Dictionary<string, FisPair>(StringComparer.Ordinal)
    {
        ["armors"] = new(
            Strings.OverlaySets,
            ["SetRaider", "SetLeather", "SetMetal", "SetMarine", "SetDCGuard", "SetSynth", "SetCombat", "SetCustom", "SetRobot"],
            Strings.OverlayParts,
            ["FullHelm", "Helm", "ArmL", "ArmR", "Torso", "LegL", "LegR", "Jetpack", "Holster", "Pack"]),
        ["powerarmors"] = new(
            Strings.OverlayType,
            ["PA_Raider", "T45", "T51", "T60", "X01"],
            Strings.OverlayParts,
            ["PowerHelm", "PowerArmL", "PowerArmR", "PowerTorso", "PowerLegL", "PowerLegR"]),
    };

    /// <summary>Tags meaning "nothing more specific" in a taggroup: picking one sets aside the rest of it.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Generic = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
    {
        ["armors"] = ["Armor", "FullArmor", "VaultSuit"],
        ["powerarmors"] = ["PowerArmor"],
        ["foods"] = ["Food"],
        ["meds"] = ["Aid"],
        ["drugs"] = ["Chem"],
    };
}
