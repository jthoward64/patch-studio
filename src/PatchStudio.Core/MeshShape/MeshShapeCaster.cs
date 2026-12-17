// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;
using System.Numerics;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

/// <summary>Finds the first armor surface drawn solid along rays, the see-through ones before it, and where they cross the wearer's skin, which is not a surface that covers.</summary>
/// <remarks>Rays are cast in batches on the <see cref="Tracer"/>'s device.</remarks>
public sealed class MeshShapeCaster
{
    // the most see-through surfaces a ray is cast on through
    private const int MaxPassed = 8;

    private readonly IReadOnlyList<(MeshPart Part, TriangleTree Tree)> _shapes;
    private readonly Func<MeshPart, AlphaMap?> _diffuse;
    private readonly FlatShapes _own;
    // the naked body's, shared by every armor worn over it
    private readonly FlatShapes? _body;
    private readonly TraceShape[] _flatShapes;
    // where each shape's triangles start, the body's after the armor's
    private readonly int[] _triangleBase;
    private readonly bool[][] _swinging;

    /// <param name="parts">The armor's shapes, and the wearer's body unless given apart, placed; skin shapes are the skin.</param>
    /// <param name="diffuse">A shape's diffuse texture's alpha, for where a ray hits a cut-out shape; null when it is not known.</param>
    /// <param name="body">A naked body already placed, whose trees are shared rather than built again; null when it is among the parts.</param>
    /// <param name="swings">Whether cloth swings free of the body on a bone; null when none does.</param>
    public MeshShapeCaster(IEnumerable<MeshPart> parts, Func<MeshPart, AlphaMap?> diffuse, NakedBody? body = null, Func<string, bool>? swings = null)
    {
        var own = Trees(parts);
        _shapes = [.. own, .. body?.Trees ?? []];
        _diffuse = diffuse;
        _own = FlatShapes.Of(own);
        _body = body?.Flat;
        var bodyShapes = _body?.Shapes ?? [];
        _flatShapes = [.. _own.Shapes, .. bodyShapes.Select(s => s with { Body = 1 })];
        _triangleBase = [.. _own.TriangleBase, .. (_body?.TriangleBase ?? []).Select(t => t + _own.Order.Length)];
        _swinging = [.. _shapes.Select(s => swings is null || s.Part.Shape.Skin ? [] : s.Part.Bones.Select(swings).ToArray())];
    }

    /// <summary>A triangle tree for each drawn shape a ray can meet.</summary>
    internal static IReadOnlyList<(MeshPart Part, TriangleTree Tree)> Trees(IEnumerable<MeshPart> parts) =>
        [.. parts.Where(p => p.Shape.Drawn && p.Indices.Length >= 3).Select(p => (p, new TriangleTree(p.Positions.Span, p.Indices.Span)))];

    /// <param name="ray">The ray.</param>
    /// <param name="side">The other limb's cloth, which the ray passes through; null when it meets all cloth.</param>
    public RayHit Cast(MeshShapeRay ray, OtherSide? side = null) => Cast([new CastRays([ray], side)])[0];

    /// <summary>Casts sets of rays together, their hits in the same order.</summary>
    /// <param name="sets">The rays.</param>
    internal RayHit[] Cast(IReadOnlyList<CastRays> sets)
    {
        List<OtherSide> sides = [.. sets.Select(s => s.Side).OfType<OtherSide>().Distinct()];
        if (sides.Count > 8)
        {
            throw new ArgumentException("At most eight other sides can be cast together", nameof(sets));
        }
        var traced = new TraceRay[sets.Sum(s => s.Traced.Length)];
        var at = 0;
        foreach (var set in sets)
        {
            set.Traced.CopyTo(traced, at);
            if (set.Side is { } side)
            {
                var bit = sides.IndexOf(side);
                for (var i = at; i < at + set.Traced.Length; i++)
                {
                    traced[i].Side = bit;
                }
            }
            at += set.Traced.Length;
        }
        var masks = Masks(sides);
        var geometry = new TraceGeometry(_own.Mesh, (_body ?? FlatShapes.None).Mesh, _own.Order.Length, OneAtLeast(_flatShapes), masks);
        var hits = Tracer.Cast(geometry, traced);
        PassSkin(geometry, traced, hits, [.. sets.SelectMany(s => s.Rays.Select(r => r.PastSkin))]);
        var (cutOut, sheer) = PassSeeThrough(geometry, traced, hits);
        var mapped = new RayHit[traced.Length];
        at = 0;
        foreach (var set in sets)
        {
            for (var i = 0; i < set.Rays.Count; i++, at++)
            {
                mapped[at] = Hit(set.Rays[i], hits[at], cutOut[at], sheer.TryGetValue(at, out var layer) ? layer : null);
            }
        }
        return mapped;
    }

    // rays meeting cloth less than their past-skin reach off the skin, back along them, cast on past it
    private static void PassSkin(TraceGeometry geometry, TraceRay[] rays, TraceHit[] hits, float[] pastSkin)
    {
        List<int> cast = [.. Enumerable.Range(0, hits.Length).Where(i => pastSkin[i] > 0)];
        for (var pass = 0; pass < MaxPassed && cast.Count > 0; pass++)
        {
            cast = [.. cast.Where(i => hits[i].Shape >= 0)];
            var back = new TraceRay[cast.Count];
            for (var k = 0; k < cast.Count; k++)
            {
                var (ray, hit) = (rays[cast[k]], hits[cast[k]]);
                back[k] = new TraceRay { Origin = ray.Origin + (ray.Direction * hit.Distance), Direction = ray.Direction * -1, Min = 0, Max = pastSkin[cast[k]], Side = -1, After = -1 };
            }
            var behind = Tracer.Cast(geometry, back);
            List<int> passed = [.. cast.Where((i, k) => behind[k].Skin >= 0 || (hits[i].Skin >= 0 && hits[i].Distance < hits[i].Skin + pastSkin[i]))];
            if (passed.Count == 0)
            {
                return;
            }
            var again = new TraceRay[passed.Count];
            for (var k = 0; k < passed.Count; k++)
            {
                var i = passed[k];
                (rays[i].Min, rays[i].After) = (hits[i].Distance, hits[i].Triangle);
                again[k] = rays[i];
            }
            var next = Tracer.Cast(geometry, again);
            for (var k = 0; k < passed.Count; k++)
            {
                hits[passed[k]] = next[k];
            }
            cast = passed;
        }
    }

    // rays meeting a surface not drawn solid where they meet it, a cut-out's hole or sheer cloth, cast on from there to
    // the first surface drawn solid; where each first passed a hole, and the first sheer cloth it passed
    private (float?[] CutOut, Dictionary<int, (TraceHit Hit, HitAlpha Alpha)> Sheer) PassSeeThrough(TraceGeometry geometry, TraceRay[] rays, TraceHit[] hits)
    {
        var cutOut = new float?[hits.Length];
        Dictionary<int, (TraceHit, HitAlpha)> sheer = [];
        var cast = Enumerable.Range(0, hits.Length).ToList();
        for (var pass = 0; pass < MaxPassed; pass++)
        {
            List<(int Ray, HitAlpha Alpha)> passed = [.. cast.Where(i => hits[i].Shape >= 0).Select(i => (i, AlphaOf(hits[i]))).Where(p => !p.Item2.Opaque)];
            if (passed.Count == 0)
            {
                break;
            }
            var again = new TraceRay[passed.Count];
            for (var k = 0; k < passed.Count; k++)
            {
                var ((i, alpha), ray, hit) = (passed[k], rays[passed[k].Ray], hits[passed[k].Ray]);
                if (alpha.Cut)
                {
                    cutOut[i] ??= hit.Distance;
                }
                else
                {
                    sheer.TryAdd(i, (hit, alpha));
                }
                (ray.Min, ray.After) = (hit.Distance, hit.Triangle);
                again[k] = ray;
            }
            var next = Tracer.Cast(geometry, again);
            for (var k = 0; k < passed.Count; k++)
            {
                hits[passed[k].Ray] = next[k];
            }
            cast = [.. passed.Select(p => p.Ray)];
        }
        return (cutOut, sheer);
    }

    private HitAlpha AlphaOf(TraceHit hit)
    {
        var part = _shapes[hit.Shape].Part;
        return Alpha(part, (hit.Triangle - _triangleBase[hit.Shape]) * 3, hit.U, hit.V);
    }

    private RayHit Hit(MeshShapeRay ray, TraceHit hit, float? cutOut, (TraceHit Hit, HitAlpha Alpha)? sheer)
    {
        // the skin is found along the whole ray, wherever a pass started
        float? skin = hit.Skin >= 0 ? hit.Skin : null;
        SheerLayer? layer = sheer is var (met, alpha) ? new SheerLayer(met.Distance, alpha) : null;
        if (hit.Shape < 0)
        {
            return new RayHit(ray, null, null, null, skin, CutOut: cutOut, Swings: sheer is { } s && Swings(s.Hit), Sheer: layer);
        }
        return new RayHit(ray, hit.Distance, _shapes[hit.Shape].Part.Name, AlphaOf(hit), skin, hit.Exit >= 0 ? hit.Exit : null, cutOut, Swings(sheer?.Hit ?? hit), layer);
    }

    private bool Swings(TraceHit hit)
    {
        var part = _shapes[hit.Shape].Part;
        var triangle = (hit.Triangle - _triangleBase[hit.Shape]) * 3;
        var indices = part.Indices.Span;
        return _swinging[hit.Shape].Length > 0 && Marked(part.VertexBones.Span, _swinging[hit.Shape], indices[triangle], indices[triangle + 1], indices[triangle + 2]);
    }

    // for each triangle, a bit for each other side whose cloth it is: two or more corners weighted most to its bones
    private byte[] Masks(List<OtherSide> sides)
    {
        var masks = new byte[Math.Max(1, _own.Order.Length + (_body?.Order.Length ?? 0))];
        for (var k = 0; k < sides.Count; k++)
        {
            for (var s = 0; s < _shapes.Count; s++)
            {
                var part = _shapes[s].Part;
                if (part.Shape.Skin || part.VertexBones.Length == 0)
                {
                    continue;
                }
                var marked = part.Bones.Select(sides[k].Bones).ToArray();
                var vertexBones = part.VertexBones.Span;
                var indices = part.Indices.Span;
                for (var t = 0; t + 2 < indices.Length; t += 3)
                {
                    if (Marked(vertexBones, marked, indices[t], indices[t + 1], indices[t + 2]))
                    {
                        masks[_triangleBase[s] + (t / 3)] |= (byte)(1 << k);
                    }
                }
            }
        }
        return masks;
    }

    private static T[] OneAtLeast<T>(T[] items)
        where T : struct => items.Length > 0 ? items : [default];

    private HitAlpha Alpha(MeshPart part, int triangle, float u, float v)
    {
        var alpha = part.Shape.Alpha;
        if (alpha is null)
        {
            return new HitAlpha(false, false, 0, null);
        }
        byte? texture = null;
        if ((alpha.Test || alpha.Blend) && part.Uvs.Length > 0 && _diffuse(part) is { } image)
        {
            var uvs = part.Uvs.Span;
            var indices = part.Indices.Span;
            var uv = ((1 - u - v) * Uv(uvs, indices[triangle])) + (u * Uv(uvs, indices[triangle + 1])) + (v * Uv(uvs, indices[triangle + 2]));
            var x = (int)(Fraction(uv.X) * image.Width) % image.Width;
            var y = (int)(Fraction(uv.Y) * image.Height) % image.Height;
            texture = image.At(x, y);
        }
        return new HitAlpha(alpha.Blend, alpha.Test, alpha.Threshold, texture);
    }

    // at least two of its corners weighted most to the bones marked
    private static bool Marked(ReadOnlySpan<ushort> vertexBones, bool[] marked, uint a, uint b, uint c) =>
        (IsMarked(vertexBones, marked, a) ? 1 : 0) + (IsMarked(vertexBones, marked, b) ? 1 : 0) + (IsMarked(vertexBones, marked, c) ? 1 : 0) >= 2;

    private static bool IsMarked(ReadOnlySpan<ushort> vertexBones, bool[] marked, uint vertex) =>
        vertex < vertexBones.Length && vertexBones[(int)vertex] < marked.Length && marked[vertexBones[(int)vertex]];

    private static Vector2 Uv(ReadOnlySpan<float> uvs, uint index) => new(uvs[(int)index * 2], uvs[((int)index * 2) + 1]);

    private static float Fraction(float value) => value - MathF.Floor(value);
}
