// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>One leg, as mesh shape checks name its parts: bands of its skin, measured from the hip down.</summary>
/// <param name="Side">Which side of the body it is on.</param>
public sealed record Leg(BodySide Side)
{
    public static Leg Left { get; } = new(BodySide.Left);

    public static Leg Right { get; } = new(BodySide.Right);

    /// <summary>Each leg, with the other beside it.</summary>
    public static IReadOnlyList<(Leg Measured, Leg Other)> Both { get; } = [(Left, Right), (Right, Left)];

    private static readonly float[] Steps = [0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f];

    // half the height of a band of skin round the leg
    private const float Band = 0.05f;

    // round the leg but for the side facing the other leg, whose rays cross into the other leg's cloth; the inner thigh
    // check covers that side
    private const SkinFacing Round = SkinFacing.Front | SkinFacing.Back | SkinFacing.Out;

    /// <summary>Round the thigh at a point down it: 0 at the hip, 1 at the knee.</summary>
    public MeshShapeCheck AroundThigh(float along) => Around(BodyPart.Thigh, Round, along);

    /// <summary>Round the calf at a point down it: 0 at the knee, 1 at the ankle.</summary>
    public MeshShapeCheck AroundCalf(float along) => Around(BodyPart.Calf, Round, along);

    /// <summary>The thigh's skin facing the other leg: a trouser leg's inner wall is near it, a skirt hangs beyond.</summary>
    public MeshShapeCheck InnerThigh => BodyChecks.Skin(new SkinArea(BodyPart.Thigh, SkinFacing.In, Side, 0.2f, 0.6f)) with { MaxDistance = 9 };

    /// <summary>The hip on this leg's side.</summary>
    public MeshShapeCheck Hip => Side == BodySide.Left ? BodyChecks.LeftHip : BodyChecks.RightHip;

    /// <summary>Nine steps down each of thigh and calf: 0 is the hip, 0.5 the knee, 1 the ankle.</summary>
    /// <param name="cloth">Which cloth counts; opaque cloth when null.</param>
    public CoverageHem Hem(ClothFilter? cloth = null) => HemFacing(Round, 0.5, cloth);

    /// <summary>As <see cref="Hem"/> by the leg's front and back only: how far panels hang, a slit at the side leaving them whole.</summary>
    /// <param name="cloth">Which cloth counts; opaque cloth when null.</param>
    public CoverageHem PanelHem(ClothFilter? cloth = null) => HemFacing(SkinFacing.Front | SkinFacing.Back, PanelCovered, cloth);

    // a panel narrower than the leg meets only part of its front and back
    private const double PanelCovered = 0.3;

    private CoverageHem HemFacing(SkinFacing facing, double covered, ClothFilter? cloth) => new(
        Regions.WholeLeg(this),
        // rounded, as the steps are floats and the bounds rules set on the hem fall on them
        [.. Steps.Select(a => (Math.Round(a / 2d, 2), Around(BodyPart.Thigh, facing, a))), .. Steps.Select(a => (Math.Round(0.5 + (a / 2d), 2), Around(BodyPart.Calf, facing, a)))],
        covered,
        cloth);

    private MeshShapeCheck Around(BodyPart part, SkinFacing facing, float along) => BodyChecks.Skin(new SkinArea(part, facing, Side, along - Band, along + Band));
}
