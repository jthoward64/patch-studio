// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

/// <summary>
/// Points spread evenly by area over a naked body's skin, each labelled by the part its skin is weighted to, which way it
/// faces, its side, and how far down its part it sits.
/// </summary>
/// <remarks>
/// A point's normal is its triangle's face, turned to agree with the vertex normals where the shape has them; bodies with
/// model space normal maps have none, and their winding faces out. On a body that weights its breasts to the chest, the
/// chest's skin round its most forward point on each side stands in for them.
/// </remarks>
public sealed class SkinSamples
{
    // how far inside the skin each ray starts, so cloth lying on it, or sunk into it by a body it was not built for, is crossed
    private const float Inset = 1.5f;

    private readonly List<Sample> _samples;

    private SkinSamples(List<Sample> samples) => _samples = samples;

    /// <param name="skin">The naked body's skin shapes, placed.</param>
    /// <param name="count">About how many points to spread over them.</param>
    public static SkinSamples Of(IReadOnlyList<MeshPart> skin, int count = 30000)
    {
        var triangles = skin.Where(p => p.Indices.Length >= 3).SelectMany(Triangles).ToList();
        var total = triangles.Sum(t => t.Area);
        var raw = new List<(Vector3 Point, Vector3 Normal, BodyPart? Part)>();
        if (total > 0)
        {
            var reached = 0d;
            var next = 0;
            foreach (var (centre, normal, area, part) in triangles)
            {
                reached += area;
                // the samples whose even share of the area falls in this triangle
                for (; next < count && total * (next + 0.5) / count <= reached; next++)
                {
                    raw.Add((centre, normal, part));
                }
            }
        }
        raw = StandInBreasts(raw);
        var heights = raw.Where(r => r.Part is not null).GroupBy(r => r.Part!.Value).ToDictionary(g => g.Key, g => (Top: g.Max(r => r.Point.Z), Bottom: g.Min(r => r.Point.Z)));
        return new SkinSamples([.. raw.Select(r => new Sample(r.Point, r.Normal, r.Part, Facing(r.Point, r.Normal), r.Point.X < 0 ? BodySide.Left : BodySide.Right,
            r.Part is { } part && heights[part] is var (top, bottom) && top - bottom > 1e-3f ? (top - r.Point.Z) / (top - bottom) : 0))]);
    }

    /// <summary>Where the rays of a check on an area start: just inside the skin at each of its points, framed on the normal.</summary>
    /// <param name="area">The area.</param>
    /// <returns>Null when the body has no skin there.</returns>
    public RayOrigins? In(SkinArea area)
    {
        List<(Vector3, Vector3)> starts = [.. Matching(area).Select(s => (s.Point, s.Normal))];
        return starts.Count > 0 ? new RayOrigins(starts, Inset, Normal: true) : null;
    }

    // bodies that leave the breasts to the chest bone: the chest's skin round its most forward point on each side, within
    // half its half-width
    private static List<(Vector3 Point, Vector3 Normal, BodyPart? Part)> StandInBreasts(List<(Vector3 Point, Vector3 Normal, BodyPart? Part)> raw)
    {
        var chest = raw.Where(r => r.Part == BodyPart.Chest).ToList();
        if (chest.Count == 0 || raw.Any(r => r.Part == BodyPart.Breast))
        {
            return raw;
        }
        var reach = chest.Select(r => MathF.Abs(r.Point.X)).Order().ElementAt(chest.Count * 95 / 100) / 2;
        var apexes = chest.Where(r => Facing(r.Point, r.Normal) == SkinFacing.Front).GroupBy(r => r.Point.X < 0).Select(g => g.MaxBy(r => r.Point.Y).Point).ToList();
        return [.. raw.Select(r => r.Part == BodyPart.Chest && apexes.Any(a => (a.X < 0) == (r.Point.X < 0) && Vector3.Distance(a, r.Point) <= reach) ? r with { Part = BodyPart.Breast } : r)];
    }

    // bodies that leave the buttocks or genitals to the pelvis bone have its skin facing back, or down, stand in
    private IEnumerable<Sample> Matching(SkinArea area)
    {
        var part = area.Part;
        var facing = area.Facing;
        if (part is BodyPart.Butt or BodyPart.Groin && !_samples.Any(s => s.Part == part))
        {
            (part, facing) = part == BodyPart.Butt ? (BodyPart.Pelvis, facing & SkinFacing.Back) : (BodyPart.Pelvis, facing & (SkinFacing.Down | SkinFacing.In));
        }
        var inPart = _samples.Where(s => (part is null || s.Part == part) && (facing & s.Facing) != 0 && s.Height >= area.From && s.Height <= area.To);
        if (area.Tip is { } tip)
        {
            inPart = Tips([.. inPart], tip);
        }
        if (area.Side != BodySide.Middle)
        {
            return inPart.Where(s => area.Side == BodySide.Both || s.Side == area.Side);
        }
        // the part's half-width, all of its skin counted, as most of a part's points lie well clear of its middle
        var widths = _samples.Where(s => part is null || s.Part == part).Select(s => MathF.Abs(s.Point.X)).Order().ToList();
        var middle = widths.Count == 0 ? 0 : widths[widths.Count * 95 / 100] / 4;
        return inPart.Where(s => MathF.Abs(s.Point.X) <= middle);
    }

    // on each side, the points round the one standing furthest out along the side's mean normal, as a breast points a little
    // outward and up, within that share of the way to the furthest point from it
    private static IEnumerable<Sample> Tips(List<Sample> samples, float share) =>
        samples.GroupBy(s => s.Side).SelectMany(side =>
        {
            var outward = Vector3.Normalize(side.Aggregate(Vector3.Zero, (sum, s) => sum + s.Normal));
            var apex = side.MaxBy(s => Vector3.Dot(s.Point, outward)).Point;
            var reach = side.Max(s => Vector3.Distance(apex, s.Point)) * share;
            return side.Where(s => Vector3.Distance(apex, s.Point) <= reach);
        });

    private static IEnumerable<(Vector3 Centre, Vector3 Normal, float Area, BodyPart? Part)> Triangles(MeshPart shape)
    {
        var (positions, indices) = (shape.Positions.ToArray(), shape.Indices.ToArray());
        var normals = shape.Normals.Length == shape.Positions.Length ? shape.Normals.ToArray() : null;
        var (vertexBones, parts) = (shape.VertexBones.ToArray(), shape.Bones.Select(PartOf).ToArray());
        BodyPart? Of(uint vertex) => vertex < vertexBones.Length && vertexBones[vertex] < parts.Length ? parts[vertexBones[vertex]] : null;
        for (var t = 0; t + 2 < indices.Length; t += 3)
        {
            var (a, b, c) = (At(positions, indices[t]), At(positions, indices[t + 1]), At(positions, indices[t + 2]));
            var face = Vector3.Cross(b - a, c - a);
            if (face.LengthSquared() <= 1e-12f)
            {
                continue;
            }
            if (normals is not null && Vector3.Dot(face, At(normals, indices[t]) + At(normals, indices[t + 1]) + At(normals, indices[t + 2])) < 0)
            {
                face = -face;
            }
            // the part most of its corners are weighted to
            var part = new[] { Of(indices[t]), Of(indices[t + 1]), Of(indices[t + 2]) }.GroupBy(p => p).OrderByDescending(g => g.Count()).First().Key;
            yield return ((a + b + c) / 3, Vector3.Normalize(face), face.Length() / 2, part);
        }
    }

    private static SkinFacing Facing(Vector3 point, Vector3 normal)
    {
        var (x, y, z) = (MathF.Abs(normal.X), MathF.Abs(normal.Y), MathF.Abs(normal.Z));
        return z >= x && z >= y ? normal.Z > 0 ? SkinFacing.Up : SkinFacing.Down
            : y >= x ? normal.Y > 0 ? SkinFacing.Front : SkinFacing.Back
            : MathF.Sign(normal.X) == MathF.Sign(point.X) ? SkinFacing.Out : SkinFacing.In;
    }

    /// <summary>The part of the body skin weighted most to a bone covers, by the bone's name in either game's skeletons.</summary>
    /// <param name="bone">The bone's name.</param>
    public static BodyPart? PartOf(string bone)
    {
        bool Has(params string[] names) => names.Any(n => bone.Contains(n, StringComparison.OrdinalIgnoreCase));
        return Has("breast") ? BodyPart.Breast
            : Has("butt") ? BodyPart.Butt
            : Has("genital", "vagina", "penis", "pussy", "clit") ? BodyPart.Groin
            : Has("thigh") ? BodyPart.Thigh
            : Has("calf") ? BodyPart.Calf
            : Has("foot", "toe") ? BodyPart.Foot
            : Has("upperarm") ? BodyPart.UpperArm
            : Has("forearm", "hand", "finger") ? BodyPart.Forearm
            : Has("clavicle", "collarbone", "shoulder") ? BodyPart.Shoulder
            : Has("neck", "head") ? BodyPart.Neck
            : Has("spine2", "chest") ? BodyPart.Chest
            : Has("spine") ? BodyPart.Belly
            : Has("pelv") ? BodyPart.Pelvis
            : null;
    }

    private static Vector3 At(float[] values, uint index) => new(values[index * 3], values[(index * 3) + 1], values[(index * 3) + 2]);

    private readonly record struct Sample(Vector3 Point, Vector3 Normal, BodyPart? Part, SkinFacing Facing, BodySide Side, float Height);
}
