// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.Coverage;
using Mutagen.Bethesda;

namespace PatchStudio.Core.Coverage;

/// <summary>The bones each region's rays start from, by the names the game's own skeletons give them.</summary>
/// <remarks>Bones every vanilla skeleton has, so skeletons that add bones keep them; breasts and genitals list the bones body skeletons add, first found first.</remarks>
public static class RegionBones
{
    // genital bones at rest sit at the skin, on some bodies just outside the cloth over it
    private const float GenitalInset = 3;

    // below the ground under the foot, however far a heel sinks the toes
    private const float UnderFoot = 25;

    private static readonly SkinSurface SkinSamples = new(Samples: 500, Inset: 0.5f);
    private static readonly SkinSurface BreastSamples = new(Samples: 200, Inset: 0.5f, Bones: ["Breast"]);
    private static readonly SkinSurface BreastUnderSamples = new(Samples: 100, Inset: 0.5f, Bones: ["Breast"], Facing: -Vector3.UnitZ);
    private static readonly SkinSurface ButtSamples = new(Samples: 200, Inset: 0.5f, Bones: ["Butt"]);
    // bodies that leave the buttocks to the pelvis bone
    private static readonly SkinSurface PelvisBackSamples = new(Samples: 200, Inset: 0.5f, Bones: ["Pelvis"], Facing: -Vector3.UnitY);

    private static readonly Dictionary<BodyRegion, RegionOrigin[]> Skyrim = new()
    {
        [BodyRegion.Pelvis] = [new BonePair("NPC Pelvis [Pelv]", "NPC Spine [Spn0]")],
        [BodyRegion.Waist] = [new BonePair("NPC Spine [Spn0]", "NPC Spine1 [Spn1]")],
        [BodyRegion.Belly] = [new BonePair("NPC Spine1 [Spn1]", "NPC Spine2 [Spn2]")],
        [BodyRegion.Chest] = [new BonePair("NPC Spine2 [Spn2]", "NPC Neck [Neck]")],
        [BodyRegion.Neck] = [new BonePair("NPC Neck [Neck]", "NPC Head [Head]")],
        [BodyRegion.LeftShoulder] = [new BonePair("NPC L Clavicle [LClv]", "NPC L UpperArm [LUar]")],
        [BodyRegion.RightShoulder] = [new BonePair("NPC R Clavicle [RClv]", "NPC R UpperArm [RUar]")],
        [BodyRegion.LeftUpperArm] = [new BonePair("NPC L UpperArm [LUar]", "NPC L Forearm [LLar]")],
        [BodyRegion.RightUpperArm] = [new BonePair("NPC R UpperArm [RUar]", "NPC R Forearm [RLar]")],
        [BodyRegion.LeftThigh] = [new BonePair("NPC L Thigh [LThg]", "NPC L Calf [LClf]")],
        [BodyRegion.RightThigh] = [new BonePair("NPC R Thigh [RThg]", "NPC R Calf [RClf]")],
        [BodyRegion.LeftCalf] = [new BonePair("NPC L Calf [LClf]", "NPC L Foot [Lft ]")],
        [BodyRegion.RightCalf] = [new BonePair("NPC R Calf [RClf]", "NPC R Foot [Rft ]")],
        [BodyRegion.LeftSole] = [new BonePair("NPC L Foot [Lft ]", "NPC L Toe0 [LToe]") { Upright = true, Inset = UnderFoot }],
        [BodyRegion.RightSole] = [new BonePair("NPC R Foot [Rft ]", "NPC R Toe0 [RToe]") { Upright = true, Inset = UnderFoot }],
        [BodyRegion.LeftBreast] = [new BonePair("NPC L Breast", "NPC L Breast01"), new BonePair("L Breast00", "L Breast03")],
        [BodyRegion.RightBreast] = [new BonePair("NPC R Breast", "NPC R Breast01"), new BonePair("R Breast00", "R Breast03")],
        // Schlongs of Skyrim and TNG: at rest the shaft reaches out in front and the scrotum hangs below where outfits shape the crotch
        [BodyRegion.Groin] = [new BoneSet(GenitalInset, "NPC GenitalsBase [GenBase]"), new BoneSet(0, "NPC Pelvis [Pelv]")],
        [BodyRegion.Skin] = [SkinSamples],
        [BodyRegion.BreastSkin] = [BreastSamples],
        [BodyRegion.BreastUnderSkin] = [BreastUnderSamples],
        [BodyRegion.ButtSkin] = [ButtSamples, PelvisBackSamples],
        [BodyRegion.Vulva] =
        [
            // each body's own set, first found: a skeleton may carry several, and another body's sit beside the crotch
            new BoneSet(GenitalInset, "NPC L Vagina01", "NPC L Vagina02", "NPC L Vagina03", "NPC R Vagina01", "NPC R Vagina02", "NPC R Vagina03", "ClitoralGlans1"),
            new BoneSet(GenitalInset, "NPC L Pussy01", "NPC L Pussy02", "NPC R Pussy01", "NPC R Pussy02"),
            new BoneSet(GenitalInset, "Vagina_L 1", "Vagina_L 2", "Vagina_R 1", "Vagina_R 2"),
            new BoneSet(0, "NPC Pelvis [Pelv]"),
        ],
    };

    private static readonly Dictionary<BodyRegion, RegionOrigin[]> Fallout4 = new()
    {
        [BodyRegion.Pelvis] = [new BonePair("Pelvis", "SPINE1")],
        [BodyRegion.Waist] = [new BonePair("SPINE1", "SPINE2")],
        [BodyRegion.Belly] = [new BonePair("SPINE2", "Chest")],
        [BodyRegion.Chest] = [new BonePair("Chest", "Neck")],
        [BodyRegion.Neck] = [new BonePair("Neck", "Head")],
        [BodyRegion.LeftShoulder] = [new BonePair("LArm_Collarbone", "LArm_UpperArm")],
        [BodyRegion.RightShoulder] = [new BonePair("RArm_Collarbone", "RArm_UpperArm")],
        [BodyRegion.LeftUpperArm] = [new BonePair("LArm_UpperArm", "LArm_ForeArm1")],
        [BodyRegion.RightUpperArm] = [new BonePair("RArm_UpperArm", "RArm_ForeArm1")],
        [BodyRegion.LeftThigh] = [new BonePair("LLeg_Thigh", "LLeg_Calf")],
        [BodyRegion.RightThigh] = [new BonePair("RLeg_Thigh", "RLeg_Calf")],
        [BodyRegion.LeftCalf] = [new BonePair("LLeg_Calf", "LLeg_Foot")],
        [BodyRegion.RightCalf] = [new BonePair("RLeg_Calf", "RLeg_Foot")],
        [BodyRegion.LeftSole] = [new BonePair("LLeg_Foot", "LLeg_Toe1") { Upright = true, Inset = UnderFoot }],
        [BodyRegion.RightSole] = [new BonePair("RLeg_Foot", "RLeg_Toe1") { Upright = true, Inset = UnderFoot }],
        [BodyRegion.LeftBreast] = [new BonePair("Breast_L_00", "Breast_L_02"), new BonePair("Breast_CBP_L_00", "Breast_CBP_L_02")],
        [BodyRegion.RightBreast] = [new BonePair("Breast_R_00", "Breast_R_02"), new BonePair("Breast_CBP_R_00", "Breast_CBP_R_02")],
        [BodyRegion.Groin] = [new BoneSet(GenitalInset, "Penis_00", "Penis_Balls_01"), new BoneSet(0, "Pelvis")],
        [BodyRegion.Skin] = [SkinSamples],
        [BodyRegion.BreastSkin] = [BreastSamples],
        [BodyRegion.BreastUnderSkin] = [BreastUnderSamples],
        [BodyRegion.ButtSkin] = [ButtSamples, PelvisBackSamples],
        [BodyRegion.Vulva] = [new BoneSet(GenitalInset, "Vagina_00", "Vagina_L_01", "Vagina_L_02", "Vagina_R_01", "Vagina_R_02"), new BoneSet(0, "Pelvis")],
    };

    /// <summary>Whether a bone belongs to the body's other side from a left or right region: cloth weighted to it is the other limb's.</summary>
    /// <param name="game">The game whose skeletons name the bones.</param>
    /// <param name="region">The region.</param>
    /// <returns>Null for a region on the body's middle.</returns>
    public static Func<string, bool>? OtherSide(GameCategory game, BodyRegion region)
    {
        var right = region is BodyRegion.LeftShoulder or BodyRegion.LeftUpperArm or BodyRegion.LeftThigh or BodyRegion.LeftCalf or BodyRegion.LeftSole;
        var left = region is BodyRegion.RightShoulder or BodyRegion.RightUpperArm or BodyRegion.RightThigh or BodyRegion.RightCalf or BodyRegion.RightSole;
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

    /// <summary>Whether a point lies on the body's other side from a left or right region, clear of its middle.</summary>
    /// <param name="region">The region.</param>
    /// <returns>Null for a region on the body's middle.</returns>
    public static Func<System.Numerics.Vector3, bool>? OtherSideAt(BodyRegion region) => region switch
    {
        // the body's left is -x; within a unit of the middle, where the legs meet, cloth is either side's
        BodyRegion.LeftShoulder or BodyRegion.LeftUpperArm or BodyRegion.LeftThigh or BodyRegion.LeftCalf or BodyRegion.LeftSole => p => p.X > 1,
        BodyRegion.RightShoulder or BodyRegion.RightUpperArm or BodyRegion.RightThigh or BodyRegion.RightCalf or BodyRegion.RightSole => p => p.X < -1,
        _ => null,
    };

    /// <summary>The bones the region's rays may start from, to take the first a skeleton has.</summary>
    /// <param name="game">The game whose skeletons name the bones.</param>
    /// <param name="region">The region.</param>
    public static IReadOnlyList<RegionOrigin> Of(GameCategory game, BodyRegion region) => game switch
    {
        GameCategory.Skyrim => Skyrim[region],
        GameCategory.Fallout4 => Fallout4[region],
        _ => throw new NotSupportedException($"Unsupported game: {game}"),
    };
}
