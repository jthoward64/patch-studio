// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using NiflySharp;
using NiflySharp.Blocks;

namespace PatchStudio.Core.Assets;

/// <summary>The triangles of a mesh's shapes in global space, placed as Outfit Studio places them.</summary>
public static class NifGeometry
{
    /// <param name="nif">The mesh.</param>
    /// <param name="skeleton">The skeleton the game uses for the mesh, when known.</param>
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static IReadOnlyList<MeshPart> Read(Stream nif, Skeleton? skeleton = null)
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
            var toGlobal = shape.IsSkinned ? SkinPlacement.ToGlobal(file, shape, skeleton) : NodeChain(file, shape);
            parts.Add(new MeshPart(
                shape.Name?.String ?? "",
                positions.SelectMany(p => Components(toGlobal.Apply(p))).ToArray(),
                normals is { Count: > 0 } && normals.Count == positions.Count ? normals.SelectMany(n => Components(toGlobal.Turn(n))).ToArray() : [],
                uvs is { Count: > 0 } && uvs.Count == positions.Count ? uvs.SelectMany(t => new[] { t.U, t.V }).ToArray() : [],
                triangles.SelectMany(t => new uint[] { t.V1, t.V2, t.V3 }).ToArray(),
                NifShapes.Describe(file, shape))
            {
                Bones = shape.IsSkinned ? file.GetShapeBoneNames(shape) : [],
                VertexBones = VertexBones.Strongest(file, shape, positions.Count),
            });
        }
        return parts;
    }

    // the shape's transform under each node above it
    private static NifTransform NodeChain(NifFile file, INiShape shape)
    {
        var toGlobal = NifTransform.From(shape.Rotation, shape.Translation, shape.Scale);
        for (var parent = file.GetParentBlock(shape); parent is NiAVObject node; parent = file.GetParentBlock(node))
        {
            toGlobal = NifTransform.From(node.Rotation, node.Translation, node.Scale).Compose(toGlobal);
        }
        return toGlobal;
    }

    private static float[] Components(Vector3 v) => [v.X, v.Y, v.Z];
}
