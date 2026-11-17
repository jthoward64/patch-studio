// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;
using System.Numerics;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.Coverage;

/// <summary>Finds the first armor surface along rays, and where they cross the wearer's skin, which is not a surface that covers.</summary>
/// <remarks>Rays are cast in batches on the <see cref="Tracer"/>'s device.</remarks>
public sealed class CoverageCaster
{
    private readonly IReadOnlyList<(MeshPart Part, TriangleTree Tree)> _shapes;
    private readonly int[] _triangleBase;
    private readonly Func<MeshPart, DdsImage?> _diffuse;
    private readonly (Float3[] Positions, int[] Triangles, TraceNode[] Nodes, int[] Order, TraceShape[] Shapes) _flat;

    /// <param name="parts">The armor's shapes, and the wearer's body unless given apart, placed; skin shapes are the skin.</param>
    /// <param name="diffuse">A shape's diffuse texture, for its alpha where a ray hits a cut-out shape; null when it is not known.</param>
    /// <param name="body">A naked body already placed, whose trees are shared rather than built again; null when it is among the parts.</param>
    public CoverageCaster(IEnumerable<MeshPart> parts, Func<MeshPart, DdsImage?> diffuse, NakedBody? body = null)
    {
        _shapes = [.. Trees(parts), .. body?.Trees ?? []];
        _diffuse = diffuse;
        _triangleBase = new int[_shapes.Count];
        List<Float3> positions = [];
        List<int> triangles = [];
        List<TraceNode> nodes = [];
        List<int> order = [];
        List<TraceShape> shapes = [];
        for (var s = 0; s < _shapes.Count; s++)
        {
            var (part, tree) = _shapes[s];
            var (vertexBase, nodeBase) = (positions.Count, nodes.Count);
            _triangleBase[s] = triangles.Count / 3;
            var span = part.Positions.Span;
            for (var v = 0; v + 2 < span.Length; v += 3)
            {
                positions.Add(new Float3(span[v], span[v + 1], span[v + 2]));
            }
            foreach (var index in part.Indices.Span[..(part.Indices.Length / 3 * 3)])
            {
                triangles.Add(vertexBase + (int)index);
            }
            nodes.AddRange(tree.Nodes.Select(n => new TraceNode
            {
                Min = new Float3(n.Min.X, n.Min.Y, n.Min.Z),
                Max = new Float3(n.Max.X, n.Max.Y, n.Max.Z),
                Start = n.Count > 0 ? n.Start + _triangleBase[s] : 0,
                Count = n.Count,
                Right = n.Count > 0 ? -1 : n.Right + nodeBase,
            }));
            order.AddRange(tree.Order.Select(t => t + _triangleBase[s]));
            shapes.Add(new TraceShape { Root = tree.Nodes.Count > 0 ? nodeBase : -1, Skin = part.Shape.Skin ? 1 : 0 });
        }
        _flat = (OneAtLeast(positions), OneAtLeast(triangles), OneAtLeast(nodes), OneAtLeast(order), OneAtLeast(shapes));
    }

    /// <summary>A triangle tree for each drawn shape a ray can meet.</summary>
    internal static IReadOnlyList<(MeshPart Part, TriangleTree Tree)> Trees(IEnumerable<MeshPart> parts) =>
        [.. parts.Where(p => p.Shape.Drawn && p.Indices.Length >= 3).Select(p => (p, new TriangleTree(p.Positions.Span, p.Indices.Span)))];

    /// <param name="ray">The ray.</param>
    /// <param name="side">The other limb's cloth, which the ray passes through; null when it meets all cloth.</param>
    public RayHit Cast(CoverageRay ray, OtherSide? side = null) => Cast([(ray, side)])[0];

    /// <summary>Casts rays together, each with the other limb's cloth it passes through, if any.</summary>
    /// <param name="rays">The rays.</param>
    public IReadOnlyList<RayHit> Cast(IReadOnlyList<(CoverageRay Ray, OtherSide? Side)> rays)
    {
        List<OtherSide> sides = [.. rays.Select(r => r.Side).OfType<OtherSide>().Distinct()];
        if (sides.Count > 8)
        {
            throw new ArgumentException("At most eight other sides can be cast together", nameof(rays));
        }
        TraceRay[] traced = [.. rays.Select(r => new TraceRay
        {
            Origin = new Float3(r.Ray.Origin.X, r.Ray.Origin.Y, r.Ray.Origin.Z),
            Direction = new Float3(r.Ray.Direction.X, r.Ray.Direction.Y, r.Ray.Direction.Z),
            Min = r.Ray.MinDistance,
            Max = r.Ray.MaxDistance,
            Side = r.Side is null ? -1 : sides.IndexOf(r.Side),
            Beyond = r.Side?.Beyond ?? 0,
        })];
        var hits = Tracer.Cast(new TraceGeometry(_flat.Positions, _flat.Triangles, _flat.Nodes, _flat.Order, _flat.Shapes, Masks(sides)), traced);
        return [.. rays.Select((r, i) => Hit(r.Ray, hits[i]))];
    }

    private RayHit Hit(CoverageRay ray, TraceHit hit)
    {
        float? skin = hit.Skin >= 0 ? hit.Skin : null;
        if (hit.Shape < 0)
        {
            return new RayHit(ray, null, null, null, skin);
        }
        var part = _shapes[hit.Shape].Part;
        return new RayHit(ray, hit.Distance, part.Name, Alpha(part, (hit.Triangle - _triangleBase[hit.Shape]) * 3, hit.U, hit.V), skin, hit.Exit >= 0 ? hit.Exit : null);
    }

    // for each triangle, a bit for each other side whose cloth it is: two or more corners weighted most to its bones
    private byte[] Masks(List<OtherSide> sides)
    {
        var masks = new byte[Math.Max(1, _flat.Triangles.Length / 3)];
        for (var k = 0; k < sides.Count; k++)
        {
            for (var s = 0; s < _shapes.Count; s++)
            {
                var part = _shapes[s].Part;
                if (part.Shape.Skin || part.VertexBones.Length == 0)
                {
                    continue;
                }
                var skipped = part.Bones.Select(sides[k].Bones).ToArray();
                var vertexBones = part.VertexBones.Span;
                var indices = part.Indices.Span;
                for (var t = 0; t + 2 < indices.Length; t += 3)
                {
                    if (Skipped(vertexBones, skipped, indices[t], indices[t + 1], indices[t + 2]))
                    {
                        masks[_triangleBase[s] + (t / 3)] |= (byte)(1 << k);
                    }
                }
            }
        }
        return masks;
    }

    private static T[] OneAtLeast<T>(List<T> items)
        where T : struct => items.Count > 0 ? [.. items] : [default];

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
            texture = image.Bgra.Span[(((y * image.Width) + x) * 4) + 3];
        }
        return new HitAlpha(alpha.Blend, alpha.Test, alpha.Threshold, texture);
    }

    // at least two of its corners weighted most to ignored bones
    private static bool Skipped(ReadOnlySpan<ushort> vertexBones, bool[] skipped, uint a, uint b, uint c) =>
        (Ignored(vertexBones, skipped, a) ? 1 : 0) + (Ignored(vertexBones, skipped, b) ? 1 : 0) + (Ignored(vertexBones, skipped, c) ? 1 : 0) >= 2;

    private static bool Ignored(ReadOnlySpan<ushort> vertexBones, bool[] skipped, uint vertex) =>
        vertex < vertexBones.Length && vertexBones[(int)vertex] < skipped.Length && skipped[vertexBones[(int)vertex]];

    private static Vector2 Uv(ReadOnlySpan<float> uvs, uint index) => new(uvs[(int)index * 2], uvs[((int)index * 2) + 1]);

    private static float Fraction(float value) => value - MathF.Floor(value);
}
