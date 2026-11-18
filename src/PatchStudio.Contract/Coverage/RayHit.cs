// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Coverage;

/// <param name="Ray">The ray.</param>
/// <param name="Distance">How far along it the first armor surface is; null when it met none within range.</param>
/// <param name="Shape">The shape it met.</param>
/// <param name="Alpha">That surface's transparency.</param>
/// <param name="Skin">How far along it the ray first crosses the wearer's skin; null when it crosses none within range.</param>
/// <param name="Through">How far along it the ray leaves the shape it met, at that shape's next surface; null when it meets none soon after, as a single sheet.</param>
/// <param name="CutOut">How far along it the ray first passed a cut-out surface where its texture cuts it away, as lace's holes; null when it passed none.</param>
/// <param name="Swings">Whether the surface met is cloth weighted to bones that swing free of the body, as a skirt's physics bones.</param>
/// <remarks>The surface met is the first drawn where the ray crosses it: a cut-out's holes are passed through.</remarks>
public readonly record struct RayHit(CoverageRay Ray, float? Distance, string? Shape, HitAlpha? Alpha, float? Skin = null, float? Through = null, float? CutOut = null, bool Swings = false)
{
    /// <summary>Whether it met an armor surface within range.</summary>
    public bool Blocked => Distance is not null;
}
