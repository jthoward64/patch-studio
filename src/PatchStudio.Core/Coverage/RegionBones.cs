// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;
using Mutagen.Bethesda;

namespace PatchStudio.Core.Coverage;

/// <summary>The bones each region runs between, by the names the game's own skeletons give them.</summary>
/// <remarks>Only bones every vanilla skeleton has; skeletons that add bones keep these.</remarks>
public static class RegionBones
{
    private static readonly Dictionary<BodyRegion, (string From, string To)> Skyrim = new()
    {
        [BodyRegion.Pelvis] = ("NPC Pelvis [Pelv]", "NPC Spine [Spn0]"),
        [BodyRegion.Waist] = ("NPC Spine [Spn0]", "NPC Spine1 [Spn1]"),
        [BodyRegion.Belly] = ("NPC Spine1 [Spn1]", "NPC Spine2 [Spn2]"),
        [BodyRegion.Chest] = ("NPC Spine2 [Spn2]", "NPC Neck [Neck]"),
        [BodyRegion.LeftShoulder] = ("NPC L Clavicle [LClv]", "NPC L UpperArm [LUar]"),
        [BodyRegion.RightShoulder] = ("NPC R Clavicle [RClv]", "NPC R UpperArm [RUar]"),
        [BodyRegion.LeftUpperArm] = ("NPC L UpperArm [LUar]", "NPC L Forearm [LLar]"),
        [BodyRegion.RightUpperArm] = ("NPC R UpperArm [RUar]", "NPC R Forearm [RLar]"),
        [BodyRegion.LeftThigh] = ("NPC L Thigh [LThg]", "NPC L Calf [LClf]"),
        [BodyRegion.RightThigh] = ("NPC R Thigh [RThg]", "NPC R Calf [RClf]"),
        [BodyRegion.LeftCalf] = ("NPC L Calf [LClf]", "NPC L Foot [Lft ]"),
        [BodyRegion.RightCalf] = ("NPC R Calf [RClf]", "NPC R Foot [Rft ]"),
    };

    private static readonly Dictionary<BodyRegion, (string From, string To)> Fallout4 = new()
    {
        [BodyRegion.Pelvis] = ("Pelvis", "SPINE1"),
        [BodyRegion.Waist] = ("SPINE1", "SPINE2"),
        [BodyRegion.Belly] = ("SPINE2", "Chest"),
        [BodyRegion.Chest] = ("Chest", "Neck"),
        [BodyRegion.LeftShoulder] = ("LArm_Collarbone", "LArm_UpperArm"),
        [BodyRegion.RightShoulder] = ("RArm_Collarbone", "RArm_UpperArm"),
        [BodyRegion.LeftUpperArm] = ("LArm_UpperArm", "LArm_ForeArm1"),
        [BodyRegion.RightUpperArm] = ("RArm_UpperArm", "RArm_ForeArm1"),
        [BodyRegion.LeftThigh] = ("LLeg_Thigh", "LLeg_Calf"),
        [BodyRegion.RightThigh] = ("RLeg_Thigh", "RLeg_Calf"),
        [BodyRegion.LeftCalf] = ("LLeg_Calf", "LLeg_Foot"),
        [BodyRegion.RightCalf] = ("RLeg_Calf", "RLeg_Foot"),
    };

    /// <param name="game">The game whose skeletons name the bones.</param>
    /// <param name="region">The region.</param>
    public static (string From, string To) Of(GameCategory game, BodyRegion region) => game switch
    {
        GameCategory.Skyrim => Skyrim[region],
        GameCategory.Fallout4 => Fallout4[region],
        _ => throw new NotSupportedException($"Unsupported game: {game}"),
    };
}
