// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Coverage;

/// <param name="Ray">The ray.</param>
/// <param name="Distance">How far along it the first armor surface is; null when it met none within range.</param>
/// <param name="Shape">The shape it met.</param>
/// <param name="Alpha">That surface's transparency.</param>
/// <param name="Skin">How far along it the ray first crosses the wearer's skin; null when it crosses none within range.</param>
public sealed record RayHit(CoverageRay Ray, float? Distance, string? Shape, HitAlpha? Alpha, float? Skin = null)
{
    /// <summary>Whether it met an armor surface within range.</summary>
    public bool Blocked => Distance is not null;
}
