// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

/// <summary>The box, aligned to the axes, that a set of shapes' vertices fill.</summary>
/// <param name="Min">The lowest corner.</param>
/// <param name="Max">The highest corner.</param>
public readonly record struct ShapeBox(Vector3 Min, Vector3 Max)
{
    /// <summary>The box round the shapes' vertices; null when they have none.</summary>
    /// <param name="parts">The shapes, placed.</param>
    public static ShapeBox? Of(IEnumerable<MeshPart> parts)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        var any = false;
        foreach (var part in parts)
        {
            var positions = part.Positions.Span;
            for (var i = 0; i + 2 < positions.Length; i += 3)
            {
                var v = new Vector3(positions[i], positions[i + 1], positions[i + 2]);
                min = Vector3.Min(min, v);
                max = Vector3.Max(max, v);
                any = true;
            }
        }
        return any ? new ShapeBox(min, max) : null;
    }

    /// <summary>The box's centre.</summary>
    public Vector3 Middle => (Min + Max) / 2;

    /// <summary>The share of the other box's extent across the ground that lies within this one's; 1 for a box with none.</summary>
    /// <param name="other">The other box.</param>
    public double GroundShare(ShapeBox other)
    {
        var width = other.Max.X - other.Min.X;
        var depth = other.Max.Y - other.Min.Y;
        var x = width > 0 ? Math.Max(0, Math.Min(Max.X, other.Max.X) - Math.Max(Min.X, other.Min.X)) / width : (other.Min.X >= Min.X && other.Min.X <= Max.X ? 1 : 0);
        var y = depth > 0 ? Math.Max(0, Math.Min(Max.Y, other.Max.Y) - Math.Max(Min.Y, other.Min.Y)) / depth : (other.Min.Y >= Min.Y && other.Min.Y <= Max.Y ? 1 : 0);
        return x * y;
    }

    /// <summary>Whether the two boxes share any point.</summary>
    /// <param name="other">The other box.</param>
    public bool Overlaps(ShapeBox other) =>
        Min.X <= other.Max.X && other.Min.X <= Max.X
        && Min.Y <= other.Max.Y && other.Min.Y <= Max.Y
        && Min.Z <= other.Max.Z && other.Min.Z <= Max.Z;
}
