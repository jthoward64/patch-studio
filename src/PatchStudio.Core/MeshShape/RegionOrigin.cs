// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.MeshShape;

/// <summary>Where on the wearer a region's rays start.</summary>
public abstract record RegionOrigin
{
    /// <summary>Where a check's rays start in a skeleton.</summary>
    /// <param name="wearer">The body the armor is checked on.</param>
    /// <param name="along">How far along the region the check sits, where the bones run from one to another.</param>
    /// <returns>Null when the wearer lacks what the region starts from.</returns>
    public abstract RayOrigins? Locate(Wearer wearer, float along);
}
