// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.MeshShape;

/// <summary>A region of scattered bones: rays start from each the skeleton has, framed upright, and along is ignored.</summary>
/// <param name="Inset">How far back each ray starts behind its bone: a bone at the skin may sit just outside the cloth over it.</param>
/// <param name="Bones">The bones, any of which a skeleton may lack.</param>
public sealed record BoneSet(float Inset, params IReadOnlyList<string> Bones) : RegionOrigin
{
    public override RayOrigins? Locate(Wearer wearer, float along)
    {
        List<(Vector3, Vector3)> starts = [.. Bones.Select(wearer.Bone).OfType<Vector3>().Select(p => (p, Vector3.UnitZ))];
        return starts.Count > 0 ? new RayOrigins(starts, Inset) : null;
    }
}
