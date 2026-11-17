// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Coverage;

/// <summary>The rays a check casts, in the space the game's skeletons stand in: up is +z, the body faces +y, its left is -x.</summary>
public static class CoverageRays
{
    private static readonly Vector3 Up = Vector3.UnitZ;
    private static readonly Vector3 Front = Vector3.UnitY;
    private static readonly Vector3 Left = -Vector3.UnitX;

    /// <param name="check">The check.</param>
    /// <param name="from">Where the region's bone starts.</param>
    /// <param name="to">Where it ends.</param>
    public static IReadOnlyList<CoverageRay> For(CoverageCheck check, Vector3 from, Vector3 to)
    {
        var directions = Directions(check.Directions, Vector3.Normalize(to - from));
        // the centres of equal sections, clear of the joints a region shares with its neighbours
        var count = Math.Max(1, check.Points);
        var points = Enumerable.Range(0, count).Select(i => Vector3.Lerp(from, to, (i + 0.5f) / count)).ToArray();
        return [.. points.SelectMany(p => directions.Select(d => new CoverageRay(p, d, check.MinDistance, check.MaxDistance)))];
    }

    private static Vector3[] Directions(RayDirections directions, Vector3 axis) => directions switch
    {
        Around around => [.. Angles(around.Count, around.From, around.To).Select(a => SquareTo(axis, a))],
        DownLeaning down => [.. Angles(down.Count, 0, 360).Select(a => Leaning(down.Degrees, a))],
        _ => throw new NotSupportedException(directions.GetType().Name),
    };

    // a full turn spreads its rays without doubling the start; a part turn includes both ends
    private static IEnumerable<float> Angles(int count, float from, float to)
    {
        var full = Math.Abs(to - from) >= 360;
        var step = count <= 1 ? 0 : (to - from) / (full ? count : count - 1);
        return Enumerable.Range(0, Math.Max(count, 0)).Select(i => from + (i * step));
    }

    // 0 degrees is the body's front; 90 its left, or up for a bone running sideways
    private static Vector3 SquareTo(Vector3 axis, float degrees)
    {
        var front = Flatten(Front, axis);
        var second = Math.Abs(Vector3.Dot(axis, Left)) > Math.Abs(Vector3.Dot(axis, Up)) ? Up : Left;
        var side = Vector3.Normalize(Flatten(second, axis) - (Vector3.Dot(second, front) * front));
        var radians = degrees * MathF.PI / 180;
        return Vector3.Normalize((MathF.Cos(radians) * front) + (MathF.Sin(radians) * side));
    }

    private static Vector3 Leaning(float lean, float around)
    {
        var (l, a) = (lean * MathF.PI / 180, around * MathF.PI / 180);
        var outward = (MathF.Cos(a) * Front) + (MathF.Sin(a) * Left);
        return Vector3.Normalize((-MathF.Cos(l) * Up) + (MathF.Sin(l) * outward));
    }

    private static Vector3 Flatten(Vector3 v, Vector3 axis) => Vector3.Normalize(v - (Vector3.Dot(v, axis) * axis));
}
