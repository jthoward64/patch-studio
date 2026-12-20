// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using System.Runtime.InteropServices;
using NiflySharp;
using NiflySharp.Blocks;
using NiflySharp.Structs;

namespace PatchStudio.Core.Assets;

/// <summary>The triangles of a mesh's shapes in global space, skinned ones placed as <see cref="SkinPlacement"/> places them.</summary>
public static class NifGeometry
{
    /// <param name="nif">The mesh.</param>
    /// <param name="skeleton">The skeleton a skinned shape is placed on, given the bones it is weighted to.</param>
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static IReadOnlyList<MeshPart> Read(Stream nif, Func<IReadOnlyList<string>, Skeleton?>? skeleton = null) => Read(NifFiles.Load(nif), skeleton);

    /// <param name="file">The mesh, parsed.</param>
    /// <param name="skeleton">The skeleton a skinned shape is placed on, given the bones it is weighted to.</param>
    public static IReadOnlyList<MeshPart> Read(NifFile file, Func<IReadOnlyList<string>, Skeleton?>? skeleton = null)
    {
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
            var bones = shape.IsSkinned ? file.GetShapeBoneNames(shape) : [];
            var toGlobal = shape.IsSkinned ? SkinPlacement.ToGlobal(file, shape, skeleton?.Invoke(bones), positions.Aggregate(Vector3.Zero, (sum, p) => sum + p) / positions.Count) : NodeChain(file, shape);
            parts.Add(new MeshPart(
                shape.Name?.String ?? "",
                Flat(positions, toGlobal.Apply),
                normals is { Count: > 0 } && normals.Count == positions.Count ? Flat(normals, toGlobal.Turn) : [],
                uvs is { Count: > 0 } && uvs.Count == positions.Count ? Flat(uvs) : [],
                Flat(triangles),
                NifShapes.Describe(file, shape))
            {
                Bones = bones,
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

    private static float[] Flat(List<Vector3> list, Func<Vector3, Vector3> place)
    {
        var vectors = CollectionsMarshal.AsSpan(list);
        var flat = new float[vectors.Length * 3];
        for (var i = 0; i < vectors.Length; i++)
        {
            var v = place(vectors[i]);
            (flat[i * 3], flat[(i * 3) + 1], flat[(i * 3) + 2]) = (v.X, v.Y, v.Z);
        }
        return flat;
    }

    private static float[] Flat(List<TexCoord> list)
    {
        var uvs = CollectionsMarshal.AsSpan(list);
        var flat = new float[uvs.Length * 2];
        for (var i = 0; i < uvs.Length; i++)
        {
            (flat[i * 2], flat[(i * 2) + 1]) = (uvs[i].U, uvs[i].V);
        }
        return flat;
    }

    private static uint[] Flat(List<Triangle> list)
    {
        var triangles = CollectionsMarshal.AsSpan(list);
        var flat = new uint[triangles.Length * 3];
        for (var i = 0; i < triangles.Length; i++)
        {
            (flat[i * 3], flat[(i * 3) + 1], flat[(i * 3) + 2]) = (triangles[i].V1, triangles[i].V2, triangles[i].V3);
        }
        return flat;
    }
}
