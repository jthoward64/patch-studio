// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>One leg, as coverage checks name its parts.</summary>
/// <param name="Name">How a reason names it.</param>
/// <param name="Thigh">Its thigh.</param>
/// <param name="Calf">Its calf.</param>
/// <param name="Inward">The azimuth toward the other leg: the body's right from the left leg, its left from the right.</param>
public sealed record Leg(string Name, BodyRegion Thigh, BodyRegion Calf, float Inward)
{
    public static Leg Left { get; } = new("left", BodyRegion.LeftThigh, BodyRegion.LeftCalf, -90);

    public static Leg Right { get; } = new("right", BodyRegion.RightThigh, BodyRegion.RightCalf, 90);

    /// <summary>Each leg, with the other beside it.</summary>
    public static IReadOnlyList<(Leg Measured, Leg Other)> Both { get; } = [(Left, Right), (Right, Left)];

    private static readonly float[] Steps = [0.1f, 0.3f, 0.5f, 0.7f, 0.9f];

    // round the leg from its outer side, short of the quarter facing the other leg: at the top of the thigh a ray that
    // way crosses into the other leg, whose cloth is not this leg's; the inner thigh check covers that side
    private static readonly Fan AroundLeg = new(135, 7);

    /// <summary>Round the thigh at a point along it.</summary>
    public CoverageCheck AroundThigh(float along) => new(new BodyPoint(Thigh, along), new Aim(-Inward), AroundLeg);

    /// <summary>Round the calf at a point along it.</summary>
    public CoverageCheck AroundCalf(float along) => new(new BodyPoint(Calf, along), new Aim(-Inward), AroundLeg);

    /// <summary>Toward the other leg: a trouser leg's inner wall is near, a skirt hangs beyond this.</summary>
    public CoverageCheck InnerThigh => new(new BodyPoint(Thigh, 0.4f), new Aim(Inward), new Cone(10, 5), MaxDistance: 9);

    /// <summary>Five steps down each of thigh and calf: 0 is the hip, 0.5 the knee, 1 the ankle.</summary>
    /// <param name="cloth">Which cloth counts; opaque cloth when null.</param>
    public CoverageHem Hem(ClothFilter? cloth = null) => new(
        $"{Name} leg",
        [.. Steps.Select(a => (a / 2d, AroundThigh(a))), .. Steps.Select(a => (0.5 + (a / 2d), AroundCalf(a)))],
        Covered: 0.5,
        cloth);
}
