// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.Coverage;

/// <summary>The skin itself: rays start at points spread evenly by area over the naked body's main shape, each framed on its outward normal.</summary>
/// <param name="Samples">How many points.</param>
/// <param name="Inset">How far inside the skin each ray starts, so cloth lying on it is crossed.</param>
/// <param name="Bones">When given, only skin weighted most to a bone whose name holds one of these, ignoring case, at two of a triangle's corners.</param>
/// <param name="Facing">When given, only skin facing within 60 degrees of this direction.</param>
/// <remarks>
/// The main shape is the one of most area: hands, feet and heads, which gloves, shoes and helmets cover, are left out. A point's
/// normal is its triangle's face, turned to agree with the vertex normals where the shape has them; bodies with model space
/// normal maps have none, and their winding faces out.
/// </remarks>
public sealed record SkinSurface(int Samples, float Inset, IReadOnlyList<string>? Bones = null, Vector3? Facing = null) : RegionOrigin
{
    public override RayOrigins? Locate(Wearer wearer, float along)
    {
        var shapes = wearer.Body.Where(p => p.Indices.Length >= 3).Select(p => (Part: p, Areas: Areas(p, Wanted(p)))).ToList();
        if (shapes.Count == 0)
        {
            return null;
        }
        var body = shapes.MaxBy(p => p.Areas[^1]);
        if (body.Areas[^1] <= 0)
        {
            return null;
        }
        var part = body.Part;
        var (positions, normals, indices) = (part.Positions.ToArray(), part.Normals.Length == part.Positions.Length ? part.Normals.ToArray() : null, part.Indices.ToArray());
        List<(Vector3, Vector3)> starts = [];
        for (var i = 0; i < Samples; i++)
        {
            // the triangle the area reaches past this sample's even share
            var triangle = Array.BinarySearch(body.Areas, body.Areas[^1] * (i + 0.5) / Samples);
            var t = (triangle < 0 ? ~triangle : triangle) * 3;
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
            starts.Add(((a + b + c) / 3, Vector3.Normalize(face)));
        }
        return starts.Count > 0 ? new RayOrigins(starts, Inset, Normal: true) : null;
    }

    // running total of the wanted triangles' areas
    private static double[] Areas(MeshPart part, Func<int, Vector3, bool> wanted)
    {
        var (positions, indices) = (part.Positions.ToArray(), part.Indices.ToArray());
        var areas = new double[indices.Length / 3];
        var total = 0d;
        for (var t = 0; t < areas.Length; t++)
        {
            var (a, b, c) = (At(positions, indices[t * 3]), At(positions, indices[(t * 3) + 1]), At(positions, indices[(t * 3) + 2]));
            var face = Vector3.Cross(b - a, c - a);
            total += wanted(t, face) ? face.Length() / 2 : 0;
            areas[t] = total;
        }
        return areas;
    }

    // whether a triangle, by its number and unnormalised face, is skin the region takes
    private Func<int, Vector3, bool> Wanted(MeshPart part)
    {
        var (indices, vertexBones) = (part.Indices.ToArray(), part.VertexBones.ToArray());
        var named = Bones is null ? null : part.Bones.Select(b => Bones.Any(n => b.Contains(n, StringComparison.OrdinalIgnoreCase))).ToArray();
        bool Named(uint vertex) => vertex < vertexBones.Length && vertexBones[vertex] < named.Length && named[vertexBones[vertex]];
        return (t, face) =>
            (named is null || (Named(indices[t * 3]) ? 1 : 0) + (Named(indices[(t * 3) + 1]) ? 1 : 0) + (Named(indices[(t * 3) + 2]) ? 1 : 0) >= 2)
            && (Facing is not { } facing || Vector3.Dot(Vector3.Normalize(face), facing) > 0.5f);
    }

    private static Vector3 At(float[] values, uint index) => new(values[index * 3], values[(index * 3) + 1], values[(index * 3) + 2]);
}
