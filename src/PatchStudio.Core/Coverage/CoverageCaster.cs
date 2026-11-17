// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;
using System.Numerics;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.Coverage;

/// <summary>Finds the first armor surface along a ray, and where it crosses the wearer's skin, which is not a surface that covers.</summary>
/// <param name="parts">The armor's shapes and the wearer's body, placed; skin shapes are the skin.</param>
/// <param name="diffuse">A shape's diffuse texture, for its alpha where a ray hits a cut-out shape; null when it is not known.</param>
public sealed class CoverageCaster(IEnumerable<MeshPart> parts, Func<MeshPart, DdsImage?> diffuse)
{
    // nearer than this is the same surface met twice, as at a seam; further, another layer
    private const float MinThickness = 0.02f;
    private const float MaxThickness = 15;

    private readonly List<(MeshPart Part, TriangleTree Tree)> _parts =
        [.. parts.Where(p => p.Shape.Drawn && !p.Shape.Skin && p.Indices.Length >= 3).Select(p => (p, new TriangleTree(p.Positions.Span, p.Indices.Span)))];

    private readonly List<(MeshPart Part, TriangleTree Tree)> _skin =
        [.. parts.Where(p => p.Shape.Drawn && p.Shape.Skin && p.Indices.Length >= 3).Select(p => (p, new TriangleTree(p.Positions.Span, p.Indices.Span)))];

    /// <param name="ray">The ray.</param>
    /// <param name="ignored">Bones whose cloth the ray passes through: a triangle mostly weighted to one is not met.</param>
    /// <param name="ignoredAt">Where that cloth is passed through; elsewhere, as at the body's middle where both legs' cloth meets, it is met.</param>
    public RayHit Cast(CoverageRay ray, Func<string, bool>? ignored = null, Func<Vector3, bool>? ignoredAt = null)
    {
        float? nearest = null;
        (MeshPart Part, int Triangle, float U, float V)? best = null;
        foreach (var (part, tree) in _parts)
        {
            var skipped = ignored is not null && part.VertexBones.Length > 0 ? part.Bones.Select(ignored).ToArray() : null;
            tree.Visit(ray.Origin, ray.Direction, nearest ?? ray.MaxDistance, (triangle, limit) =>
            {
                var indices = part.Indices.Span;
                var t = triangle * 3;
                if (Intersect(ray, part, t) is var (distance, u, v) && distance >= ray.MinDistance && distance <= limit
                    && !(skipped is not null && Skipped(part.VertexBones.Span, skipped, indices[t], indices[t + 1], indices[t + 2])
                        && (ignoredAt is null || ignoredAt(ray.Origin + (ray.Direction * distance)))))
                {
                    (nearest, best) = (distance, (part, t, u, v));
                    return distance;
                }
                return limit;
            });
        }
        var skin = Skin(ray);
        return best is { } hit && nearest is { } met
            ? new RayHit(ray, met, hit.Part.Name, Alpha(hit.Part, hit.Triangle, hit.U, hit.V), skin, Exit(ray, hit.Part, met))
            : new RayHit(ray, null, null, null, skin);
    }

    // the same shape's next surface past where the ray met it, within a plate's thickness
    private float? Exit(CoverageRay ray, MeshPart part, float met)
    {
        var tree = _parts.First(p => ReferenceEquals(p.Part, part)).Tree;
        float? exit = null;
        tree.Visit(ray.Origin, ray.Direction, met + MaxThickness, (triangle, limit) =>
        {
            if (Intersect(ray, part, triangle * 3) is var (distance, _, _) && distance > met + MinThickness && distance <= limit)
            {
                exit = distance;
                return distance;
            }
            return limit;
        });
        return exit;
    }

    // the nearest crossing of any skin shape, from the ray's start to its reach
    private float? Skin(CoverageRay ray)
    {
        float? nearest = null;
        foreach (var (part, tree) in _skin)
        {
            tree.Visit(ray.Origin, ray.Direction, nearest ?? ray.MaxDistance, (triangle, limit) =>
            {
                if (Intersect(ray, part, triangle * 3) is var (distance, _, _) && distance >= 0 && distance <= limit)
                {
                    nearest = distance;
                    return distance;
                }
                return limit;
            });
        }
        return nearest;
    }

    private HitAlpha Alpha(MeshPart part, int triangle, float u, float v)
    {
        var alpha = part.Shape.Alpha;
        if (alpha is null)
        {
            return new HitAlpha(false, false, 0, null);
        }
        byte? texture = null;
        if ((alpha.Test || alpha.Blend) && part.Uvs.Length > 0 && diffuse(part) is { } image)
        {
            var uvs = part.Uvs.Span;
            var indices = part.Indices.Span;
            var uv = ((1 - u - v) * Uv(uvs, indices[triangle])) + (u * Uv(uvs, indices[triangle + 1])) + (v * Uv(uvs, indices[triangle + 2]));
            var x = (int)(Fraction(uv.X) * image.Width) % image.Width;
            var y = (int)(Fraction(uv.Y) * image.Height) % image.Height;
            texture = image.Bgra.Span[(((y * image.Width) + x) * 4) + 3];
        }
        return new HitAlpha(alpha.Blend, alpha.Test, alpha.Threshold, texture);
    }

    // at least two of its corners weighted most to ignored bones
    private static bool Skipped(ReadOnlySpan<ushort> vertexBones, bool[] skipped, uint a, uint b, uint c) =>
        (Ignored(vertexBones, skipped, a) ? 1 : 0) + (Ignored(vertexBones, skipped, b) ? 1 : 0) + (Ignored(vertexBones, skipped, c) ? 1 : 0) >= 2;

    private static bool Ignored(ReadOnlySpan<ushort> vertexBones, bool[] skipped, uint vertex) =>
        vertex < vertexBones.Length && vertexBones[(int)vertex] < skipped.Length && skipped[vertexBones[(int)vertex]];

    // the triangle whose first index is at the given place in the shape's indices
    private static (float Distance, float U, float V)? Intersect(CoverageRay ray, MeshPart part, int first)
    {
        var positions = part.Positions.Span;
        var indices = part.Indices.Span;
        return Intersect(ray, Vertex(positions, indices[first]), Vertex(positions, indices[first + 1]), Vertex(positions, indices[first + 2]));
    }

    // Möller-Trumbore, both faces
    private static (float Distance, float U, float V)? Intersect(CoverageRay ray, Vector3 a, Vector3 b, Vector3 c)
    {
        var (ab, ac) = (b - a, c - a);
        var p = Vector3.Cross(ray.Direction, ac);
        var det = Vector3.Dot(ab, p);
        if (MathF.Abs(det) < 1e-9f)
        {
            return null;
        }
        var inverse = 1 / det;
        var s = ray.Origin - a;
        var u = Vector3.Dot(s, p) * inverse;
        if (u is < 0 or > 1)
        {
            return null;
        }
        var q = Vector3.Cross(s, ab);
        var v = Vector3.Dot(ray.Direction, q) * inverse;
        if (v < 0 || u + v > 1)
        {
            return null;
        }
        var distance = Vector3.Dot(ac, q) * inverse;
        return distance > 0 ? (distance, u, v) : null;
    }

    // slab test against the part's box, within the ray's range
    private static Vector3 Vertex(ReadOnlySpan<float> positions, uint index) => new(positions[(int)index * 3], positions[((int)index * 3) + 1], positions[((int)index * 3) + 2]);

    private static Vector2 Uv(ReadOnlySpan<float> uvs, uint index) => new(uvs[(int)index * 2], uvs[((int)index * 2) + 1]);

    private static float Fraction(float value) => value - MathF.Floor(value);
}
