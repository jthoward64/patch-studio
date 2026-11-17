// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using NiflySharp;
using NiflySharp.Blocks;
using NiflySharp.Structs;

namespace PatchStudio.Core.Assets;

/// <summary>The triangles of a mesh's shapes, placed by their own transforms and those of the nodes above them.</summary>
public static class NifGeometry
{
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static IReadOnlyList<MeshPart> Read(Stream nif)
    {
        var file = new NifFile();
        if (file.Load(nif, new NifFileLoadOptions()) != 0)
        {
            throw new InvalidDataException("The mesh does not parse.");
        }
        var parts = new List<MeshPart>();
        foreach (var shape in file.GetShapes())
        {
            var (positions, normals, uvs, triangles) = shape switch
            {
                BSTriShape tri => (tri.VertexPositions, tri.Normals, tri.UVs, tri.Triangles),
                _ when shape.GeometryData is { } data => (data.Vertices, data.Normals, data.UVSets, data.Triangles),
                _ => (null, null, null, null),
            };
            if (positions is not { Count: > 0 } || triangles is not { Count: > 0 })
            {
                continue;
            }
            var levels = Levels(file, shape);
            parts.Add(new MeshPart(
                shape.Name?.String ?? "",
                positions.SelectMany(p => Components(Place(levels, p))).ToArray(),
                normals is { Count: > 0 } && normals.Count == positions.Count ? normals.SelectMany(n => Components(Turn(levels, n))).ToArray() : [],
                uvs is { Count: > 0 } && uvs.Count == positions.Count ? uvs.SelectMany(t => new[] { t.U, t.V }).ToArray() : [],
                triangles.SelectMany(t => new uint[] { t.V1, t.V2, t.V3 }).ToArray(),
                NifShapes.Describe(file, shape)));
        }
        return parts;
    }

    // the shape's transform, then each node's above it, innermost first
    private static List<(Matrix33 Rotation, Vector3 Translation, float Scale)> Levels(NifFile file, INiShape shape)
    {
        var levels = new List<(Matrix33, Vector3, float)> { (shape.Rotation, shape.Translation, shape.Scale) };
        for (var parent = file.GetParentBlock(shape); parent is NiAVObject node; parent = file.GetParentBlock(node))
        {
            levels.Add((node.Rotation, node.Translation, node.Scale));
        }
        return levels;
    }

    private static Vector3 Place(List<(Matrix33 Rotation, Vector3 Translation, float Scale)> levels, Vector3 v)
    {
        foreach (var (rotation, translation, scale) in levels)
        {
            v = (Rotate(rotation, v) * scale) + translation;
        }
        return v;
    }

    private static Vector3 Turn(List<(Matrix33 Rotation, Vector3 Translation, float Scale)> levels, Vector3 v)
    {
        foreach (var (rotation, _, _) in levels)
        {
            v = Rotate(rotation, v);
        }
        return v;
    }

    // as nifly's Matrix3: each row dotted with the vector
    private static Vector3 Rotate(Matrix33 r, Vector3 v) =>
        new((r.M11 * v.X) + (r.M12 * v.Y) + (r.M13 * v.Z), (r.M21 * v.X) + (r.M22 * v.Y) + (r.M23 * v.Z), (r.M31 * v.X) + (r.M32 * v.Y) + (r.M33 * v.Z));

    private static float[] Components(Vector3 v) => [v.X, v.Y, v.Z];
}
