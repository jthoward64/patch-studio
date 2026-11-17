// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Coverage;

/// <summary>A region running from one bone to another: rays start the check's share of the way along, framed on that line.</summary>
/// <param name="From">The bone the region starts from.</param>
/// <param name="To">The bone it runs to.</param>
public sealed record BonePair(string From, string To) : RegionOrigin
{
    public override RayOrigins? Locate(Wearer wearer, float along) =>
        wearer.Bone(From) is { } from && wearer.Bone(To) is { } to ? new RayOrigins([(Vector3.Lerp(from, to, along), Vector3.Normalize(to - from))]) : null;
}
