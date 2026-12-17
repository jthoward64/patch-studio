// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.MeshShape;

/// <summary>A region running from one bone to another: rays start the check's share of the way along, framed on that line.</summary>
/// <param name="From">The bone the region starts from.</param>
/// <param name="To">The bone it runs to.</param>
public sealed record BonePair(string From, string To) : RegionOrigin
{
    /// <summary>Whether rays are framed upright, as the body stands, rather than on the line between the bones.</summary>
    public bool Upright { get; init; }

    /// <summary>How far back each ray starts behind its point.</summary>
    public float Inset { get; init; }

    // bones at one point, as some creature skeletons have, run no way to frame rays on
    public override RayOrigins? Locate(Wearer wearer, float along) =>
        wearer.Bone(From) is { } from && wearer.Bone(To) is { } to && (to - from).LengthSquared() > 1e-6f
            ? new RayOrigins([(Vector3.Lerp(from, to, along), Upright ? Vector3.UnitZ : Vector3.Normalize(to - from))], Inset)
            : null;
}
