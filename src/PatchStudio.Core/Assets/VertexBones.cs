// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp;
using NiflySharp.Blocks;
using NiflySharp.Structs;

namespace PatchStudio.Core.Assets;

/// <summary>Each vertex's most heavily weighted bone, read as nifly reads skin weights (<c>GetShapeBoneWeights</c>).</summary>
public static class VertexBones
{
    /// <param name="file">The mesh holding the shape.</param>
    /// <param name="shape">The shape.</param>
    /// <param name="vertexCount">The shape's vertices.</param>
    /// <returns>For each vertex, an index into <see cref="NifFile.GetShapeBoneNames"/>; empty when the shape is not skinned.</returns>
    public static ushort[] Strongest(NifFile file, INiShape shape, int vertexCount)
    {
        if (!shape.IsSkinned)
        {
            return [];
        }
        if (shape is BSTriShape tri)
        {
            return tri.VertexDataSSE is { } sse && sse.Count == vertexCount ? [.. sse.Select(v => Strongest(v.BoneIndices, v.BoneWeights))]
                : tri.VertexData is { } data && data.Count == vertexCount ? [.. data.Select(v => Strongest(v.BoneIndices, v.BoneWeights))]
                : [];
        }
        if (file.GetBlock<NiSkinInstance>(shape.SkinInstanceRef) is not { Data: { } dataRef } || file.GetBlock(dataRef) is not { BoneList: { } bones })
        {
            return [];
        }
        var strongest = new ushort[vertexCount];
        var weights = new float[vertexCount];
        for (var bone = 0; bone < bones.Count; bone++)
        {
            foreach (var weight in bones[bone].VertexWeights ?? [])
            {
                if (weight.Index < vertexCount && weight.Weight > weights[weight.Index])
                {
                    weights[weight.Index] = weight.Weight;
                    strongest[weight.Index] = (ushort)bone;
                }
            }
        }
        return strongest;
    }

    private static ushort Strongest(BoneIndices4 indices, BoneWeights4 weights)
    {
        var best = 0;
        for (var i = 1; i < BoneWeights4.Length; i++)
        {
            if (weights[i] > weights[best])
            {
                best = i;
            }
        }
        return indices[best];
    }
}
