// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;
using System.Numerics;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.Coverage;

/// <summary>Finds the first armor surface along a ray. The wearer's skin, which outfits carry under their cloth, is not a surface.</summary>
/// <param name="parts">The armor's shapes, placed.</param>
/// <param name="diffuse">A shape's diffuse texture, for its alpha where a ray hits a cut-out shape; null when it is not known.</param>
public sealed class CoverageCaster(IEnumerable<MeshPart> parts, Func<MeshPart, DdsImage?> diffuse)
{
    private readonly List<(MeshPart Part, Vector3 Min, Vector3 Max)> _parts =
        [.. parts.Where(p => !p.Shape.Skin && p.Indices.Length >= 3).Select(p => (p, Bounds(p).Min, Bounds(p).Max))];

    /// <param name="ray">The ray.</param>
    /// <param name="ignored">Bones whose cloth the ray passes through: a triangle mostly weighted to one is not met.</param>
    /// <param name="ignoredAt">Where that cloth is passed through; elsewhere, as at the body's middle where both legs' cloth meets, it is met.</param>
    public RayHit Cast(CoverageRay ray, Func<string, bool>? ignored = null, Func<Vector3, bool>? ignoredAt = null)
    {
        var nearest = float.MaxValue;
        (MeshPart Part, int Triangle, float U, float V)? best = null;
        foreach (var (part, min, max) in _parts)
        {
            if (!Meets(ray, min, max))
            {
                continue;
            }
            var positions = part.Positions.Span;
            var indices = part.Indices.Span;
            var skipped = ignored is not null && part.VertexBones.Length > 0 ? part.Bones.Select(ignored).ToArray() : null;
            for (var t = 0; t + 2 < indices.Length; t += 3)
            {
                if (Intersect(ray, Vertex(positions, indices[t]), Vertex(positions, indices[t + 1]), Vertex(positions, indices[t + 2])) is var (distance, u, v)
                    && distance >= ray.MinDistance && distance <= ray.MaxDistance && distance < nearest
                    && !(skipped is not null && Skipped(part.VertexBones.Span, skipped, indices[t], indices[t + 1], indices[t + 2])
                        && (ignoredAt is null || ignoredAt(ray.Origin + (ray.Direction * distance)))))
                {
                    nearest = distance;
                    best = (part, t, u, v);
                }
            }
        }
        return best is { } hit ? new RayHit(ray, nearest, hit.Part.Name, Alpha(hit.Part, hit.Triangle, hit.U, hit.V)) : new RayHit(ray, null, null, null);
    }

    private HitAlpha Alpha(MeshPart part, int triangle, float u, float v)
    {
        var alpha = part.Shape.Alpha;
        if (alpha is null)
        {
            return new HitAlpha(false, false, 0, null);
        }
        byte? texture = null;
        if (alpha.Test && part.Uvs.Length > 0 && diffuse(part) is { } image)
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
    private static bool Meets(CoverageRay ray, Vector3 min, Vector3 max)
    {
        var (near, far) = (0f, ray.MaxDistance);
        for (var axis = 0; axis < 3; axis++)
        {
            var (o, d, lo, hi) = (ray.Origin[axis], ray.Direction[axis], min[axis], max[axis]);
            if (MathF.Abs(d) < 1e-9f)
            {
                if (o < lo || o > hi)
                {
                    return false;
                }
                continue;
            }
            var (t1, t2) = ((lo - o) / d, (hi - o) / d);
            (near, far) = (MathF.Max(near, MathF.Min(t1, t2)), MathF.Min(far, MathF.Max(t1, t2)));
            if (near > far)
            {
                return false;
            }
        }
        return true;
    }

    private static (Vector3 Min, Vector3 Max) Bounds(MeshPart part)
    {
        var positions = part.Positions.Span;
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        for (var i = 0; i + 2 < positions.Length; i += 3)
        {
            var p = new Vector3(positions[i], positions[i + 1], positions[i + 2]);
            (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
        }
        return (min, max);
    }

    private static Vector3 Vertex(ReadOnlySpan<float> positions, uint index) => new(positions[(int)index * 3], positions[((int)index * 3) + 1], positions[((int)index * 3) + 2]);

    private static Vector2 Uv(ReadOnlySpan<float> uvs, uint index) => new(uvs[(int)index * 2], uvs[((int)index * 2) + 1]);

    private static float Fraction(float value) => value - MathF.Floor(value);
}
