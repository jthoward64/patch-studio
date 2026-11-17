// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using NiflySharp;
using NiflySharp.Blocks;

namespace PatchStudio.Core.Assets;

/// <summary>The triangles of a mesh's shapes, with each shape's own transform applied; parent node transforms are not.</summary>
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
            parts.Add(new MeshPart(
                shape.Name?.String ?? "",
                positions.SelectMany(p => Components(Place(shape, p))).ToArray(),
                normals is { Count: > 0 } && normals.Count == positions.Count ? normals.SelectMany(n => Components(Turn(shape, n))).ToArray() : [],
                uvs is { Count: > 0 } && uvs.Count == positions.Count ? uvs.SelectMany(t => new[] { t.U, t.V }).ToArray() : [],
                triangles.SelectMany(t => new uint[] { t.V1, t.V2, t.V3 }).ToArray(),
                NifShapes.Describe(file, shape)));
        }
        return parts;
    }

    // as nifly's Matrix3: each row dotted with the vector
    private static Vector3 Turn(INiShape shape, Vector3 v)
    {
        var r = shape.Rotation;
        return new Vector3((r.M11 * v.X) + (r.M12 * v.Y) + (r.M13 * v.Z), (r.M21 * v.X) + (r.M22 * v.Y) + (r.M23 * v.Z), (r.M31 * v.X) + (r.M32 * v.Y) + (r.M33 * v.Z));
    }

    private static Vector3 Place(INiShape shape, Vector3 v) => (Turn(shape, v) * shape.Scale) + shape.Translation;

    private static float[] Components(Vector3 v) => [v.X, v.Y, v.Z];
}
