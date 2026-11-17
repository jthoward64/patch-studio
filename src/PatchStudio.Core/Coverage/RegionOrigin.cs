// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Coverage;

/// <summary>The bones a region's rays start from, by the names a skeleton gives them.</summary>
public abstract record RegionOrigin
{
    /// <summary>Where a check's rays start in a skeleton.</summary>
    /// <param name="bone">Where a bone of the skeleton the armor is worn on sits, or null when it has no such bone.</param>
    /// <param name="along">How far along the region the check sits, where the bones run from one to another.</param>
    /// <returns>Null when the skeleton lacks the bones.</returns>
    public abstract RayOrigins? Locate(Func<string, Vector3?> bone, float along);
}
