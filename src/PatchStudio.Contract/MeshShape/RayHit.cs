// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <param name="Ray">The ray.</param>
/// <param name="Distance">How far along it the first armor surface drawn solid is; null when it met none within range.</param>
/// <param name="Shape">The shape it met.</param>
/// <param name="Alpha">That surface's transparency.</param>
/// <param name="Skin">How far along it the ray first crosses the wearer's skin; null when it crosses none within range.</param>
/// <param name="Through">How far along it the ray leaves the shape it met, at that shape's next surface; null when it meets none soon after, as a single sheet.</param>
/// <param name="CutOut">How far along it the ray first passed a cut-out surface where its texture cuts it away, as lace's holes; null when it passed none.</param>
/// <param name="Swings">Whether the first surface drawn is cloth weighted to bones that swing free of the body, as a skirt's physics bones.</param>
/// <param name="Sheer">The first sheer cloth the ray passed through; null when it passed none.</param>
/// <remarks>A cut-out's holes and sheer cloth are passed through, so what lies behind them is met.</remarks>
public readonly record struct RayHit(MeshShapeRay Ray, float? Distance, string? Shape, HitAlpha? Alpha, float? Skin = null, float? Through = null, float? CutOut = null, bool Swings = false, SheerLayer? Sheer = null)
{
    /// <summary>How far along it the ray first passed a see-through surface, a cut-out's hole or sheer cloth; null when it passed none.</summary>
    public float? Passed => CutOut is { } cut && Sheer is { } sheer ? MathF.Min(cut, sheer.Distance) : CutOut ?? Sheer?.Distance;

    /// <summary>How far along it the first surface drawn is, sheer or solid; null when it met none.</summary>
    public float? Drawn => Sheer?.Distance ?? Distance;

    /// <summary>Whether it met an armor surface drawn solid within range.</summary>
    public bool Blocked => Distance is not null;
}
