// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;
using Mutagen.Bethesda;

namespace PatchStudio.Core.Coverage;

/// <summary>The bones each region runs between, by the names the game's own skeletons give them.</summary>
/// <remarks>Bones every vanilla skeleton has, so skeletons that add bones keep them; breasts list the pairs body skeletons use, first found first.</remarks>
public static class RegionBones
{
    private static readonly Dictionary<BodyRegion, (string From, string To)[]> Skyrim = new()
    {
        [BodyRegion.Pelvis] = [("NPC Pelvis [Pelv]", "NPC Spine [Spn0]")],
        [BodyRegion.Waist] = [("NPC Spine [Spn0]", "NPC Spine1 [Spn1]")],
        [BodyRegion.Belly] = [("NPC Spine1 [Spn1]", "NPC Spine2 [Spn2]")],
        [BodyRegion.Chest] = [("NPC Spine2 [Spn2]", "NPC Neck [Neck]")],
        [BodyRegion.LeftShoulder] = [("NPC L Clavicle [LClv]", "NPC L UpperArm [LUar]")],
        [BodyRegion.RightShoulder] = [("NPC R Clavicle [RClv]", "NPC R UpperArm [RUar]")],
        [BodyRegion.LeftUpperArm] = [("NPC L UpperArm [LUar]", "NPC L Forearm [LLar]")],
        [BodyRegion.RightUpperArm] = [("NPC R UpperArm [RUar]", "NPC R Forearm [RLar]")],
        [BodyRegion.LeftThigh] = [("NPC L Thigh [LThg]", "NPC L Calf [LClf]")],
        [BodyRegion.RightThigh] = [("NPC R Thigh [RThg]", "NPC R Calf [RClf]")],
        [BodyRegion.LeftCalf] = [("NPC L Calf [LClf]", "NPC L Foot [Lft ]")],
        [BodyRegion.RightCalf] = [("NPC R Calf [RClf]", "NPC R Foot [Rft ]")],
        [BodyRegion.LeftBreast] = [("NPC L Breast", "NPC L Breast01"), ("L Breast00", "L Breast03")],
        [BodyRegion.RightBreast] = [("NPC R Breast", "NPC R Breast01"), ("R Breast00", "R Breast03")],
        // Schlongs of Skyrim and TNG; the shaft's own bones reach out in front of the body at rest, so only its base
        [BodyRegion.Groin] = [("NPC GenitalsBase [GenBase]", "NPC GenitalsScrotum [GenScrot]")],
    };

    private static readonly Dictionary<BodyRegion, (string From, string To)[]> Fallout4 = new()
    {
        [BodyRegion.Pelvis] = [("Pelvis", "SPINE1")],
        [BodyRegion.Waist] = [("SPINE1", "SPINE2")],
        [BodyRegion.Belly] = [("SPINE2", "Chest")],
        [BodyRegion.Chest] = [("Chest", "Neck")],
        [BodyRegion.LeftShoulder] = [("LArm_Collarbone", "LArm_UpperArm")],
        [BodyRegion.RightShoulder] = [("RArm_Collarbone", "RArm_UpperArm")],
        [BodyRegion.LeftUpperArm] = [("LArm_UpperArm", "LArm_ForeArm1")],
        [BodyRegion.RightUpperArm] = [("RArm_UpperArm", "RArm_ForeArm1")],
        [BodyRegion.LeftThigh] = [("LLeg_Thigh", "LLeg_Calf")],
        [BodyRegion.RightThigh] = [("RLeg_Thigh", "RLeg_Calf")],
        [BodyRegion.LeftCalf] = [("LLeg_Calf", "LLeg_Foot")],
        [BodyRegion.RightCalf] = [("RLeg_Calf", "RLeg_Foot")],
        [BodyRegion.LeftBreast] = [("Breast_L_00", "Breast_L_02"), ("Breast_CBP_L_00", "Breast_CBP_L_02")],
        [BodyRegion.RightBreast] = [("Breast_R_00", "Breast_R_02"), ("Breast_CBP_R_00", "Breast_CBP_R_02")],
        [BodyRegion.Groin] = [("Penis_00", "Penis_Balls_02")],
    };

    /// <summary>Whether a bone belongs to the body's other side from a left or right region: cloth weighted to it is the other limb's.</summary>
    /// <param name="game">The game whose skeletons name the bones.</param>
    /// <param name="region">The region.</param>
    /// <returns>Null for a region on the body's middle.</returns>
    public static Func<string, bool>? OtherSide(GameCategory game, BodyRegion region)
    {
        var right = region is BodyRegion.LeftShoulder or BodyRegion.LeftUpperArm or BodyRegion.LeftThigh or BodyRegion.LeftCalf;
        var left = region is BodyRegion.RightShoulder or BodyRegion.RightUpperArm or BodyRegion.RightThigh or BodyRegion.RightCalf;
        if (!right && !left)
        {
            return null;
        }
        var side = right ? "R" : "L";
        return game switch
        {
            GameCategory.Skyrim => bone => bone.Contains($"NPC {side} ", StringComparison.Ordinal) || bone.StartsWith($"{side} ", StringComparison.Ordinal),
            GameCategory.Fallout4 => bone => bone.StartsWith($"{side}Leg_", StringComparison.Ordinal) || bone.StartsWith($"{side}Arm_", StringComparison.Ordinal),
            _ => throw new NotSupportedException($"Unsupported game: {game}"),
        };
    }

    /// <summary>The pairs of bones the region may run between, to take the first a skeleton has.</summary>
    /// <summary>Whether a point lies on the body's other side from a left or right region, clear of its middle.</summary>
    /// <param name="region">The region.</param>
    /// <returns>Null for a region on the body's middle.</returns>
    public static Func<System.Numerics.Vector3, bool>? OtherSideAt(BodyRegion region) => region switch
    {
        // the body's left is -x; within a unit of the middle, where the legs meet, cloth is either side's
        BodyRegion.LeftShoulder or BodyRegion.LeftUpperArm or BodyRegion.LeftThigh or BodyRegion.LeftCalf => p => p.X > 1,
        BodyRegion.RightShoulder or BodyRegion.RightUpperArm or BodyRegion.RightThigh or BodyRegion.RightCalf => p => p.X < -1,
        _ => null,
    };

    /// <param name="game">The game whose skeletons name the bones.</param>
    /// <param name="region">The region.</param>
    public static IReadOnlyList<(string From, string To)> Of(GameCategory game, BodyRegion region) => game switch
    {
        GameCategory.Skyrim => Skyrim[region],
        GameCategory.Fallout4 => Fallout4[region],
        _ => throw new NotSupportedException($"Unsupported game: {game}"),
    };
}
