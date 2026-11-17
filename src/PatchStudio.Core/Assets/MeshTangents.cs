// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets;

/// <summary>Per-vertex tangents and bitangents from a shape's positions, normals and UVs, for drawing its normal map.</summary>
public static class MeshTangents
{
    /// <returns>x, y, z for each vertex; empty when the shape lacks normals or UVs.</returns>
    public static (float[] Tangents, float[] Bitangents) Of(MeshPart part)
    {
        var positions = part.Positions.Span;
        var normals = part.Normals.Span;
        var uvs = part.Uvs.Span;
        var indices = part.Indices.Span;
        var count = positions.Length / 3;
        if (normals.Length != count * 3 || uvs.Length != count * 2)
        {
            return ([], []);
        }
        var tangents = new Vector3[count];
        var bitangents = new Vector3[count];
        for (var i = 0; i + 2 < indices.Length; i += 3)
        {
            var (a, b, c) = ((int)indices[i], (int)indices[i + 1], (int)indices[i + 2]);
            if (a >= count || b >= count || c >= count)
            {
                continue;
            }
            var (e1, e2) = (Point(positions, b) - Point(positions, a), Point(positions, c) - Point(positions, a));
            var (du1, dv1) = (uvs[b * 2] - uvs[a * 2], uvs[(b * 2) + 1] - uvs[(a * 2) + 1]);
            var (du2, dv2) = (uvs[c * 2] - uvs[a * 2], uvs[(c * 2) + 1] - uvs[(a * 2) + 1]);
            var det = (du1 * dv2) - (du2 * dv1);
            if (MathF.Abs(det) < 1e-12f)
            {
                continue;
            }
            var t = ((e1 * dv2) - (e2 * dv1)) / det;
            var s = ((e2 * du1) - (e1 * du2)) / det;
            foreach (var v in (int[])[a, b, c])
            {
                tangents[v] += t;
                bitangents[v] += s;
            }
        }
        var outT = new float[count * 3];
        var outB = new float[count * 3];
        for (var v = 0; v < count; v++)
        {
            var n = Vector3.Normalize(Point(normals, v));
            var t = tangents[v] - (n * Vector3.Dot(n, tangents[v]));
            t = t.LengthSquared() > 1e-12f ? Vector3.Normalize(t) : Perpendicular(n);
            var b = Vector3.Cross(n, t) * (Vector3.Dot(Vector3.Cross(n, t), bitangents[v]) < 0 ? -1 : 1);
            (outT[v * 3], outT[(v * 3) + 1], outT[(v * 3) + 2]) = (t.X, t.Y, t.Z);
            (outB[v * 3], outB[(v * 3) + 1], outB[(v * 3) + 2]) = (b.X, b.Y, b.Z);
        }
        return (outT, outB);
    }

    private static Vector3 Point(ReadOnlySpan<float> xyz, int i) => new(xyz[i * 3], xyz[(i * 3) + 1], xyz[(i * 3) + 2]);

    private static Vector3 Perpendicular(Vector3 n) => Vector3.Normalize(Vector3.Cross(n, MathF.Abs(n.X) < 0.9f ? Vector3.UnitX : Vector3.UnitY));
}
