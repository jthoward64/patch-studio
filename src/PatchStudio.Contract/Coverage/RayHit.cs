// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Coverage;

/// <param name="Ray">The ray.</param>
/// <param name="Distance">How far along it the first armor surface is; null when it met none within range.</param>
/// <param name="Shape">The shape it met.</param>
/// <param name="Alpha">That surface's transparency.</param>
public sealed record RayHit(CoverageRay Ray, float? Distance, string? Shape, HitAlpha? Alpha)
{
    /// <summary>Whether it met an armor surface within range.</summary>
    public bool Blocked => Distance is not null;
}
