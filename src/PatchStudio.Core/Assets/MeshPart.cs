// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets;

/// <summary>One shape's triangles, ready to draw.</summary>
/// <param name="Name">The shape's name in the mesh.</param>
/// <param name="Positions">x, y, z for each vertex, in the mesh's space.</param>
/// <param name="Normals">x, y, z for each vertex; empty when the shape has none.</param>
/// <param name="Uvs">u, v for each vertex; empty when the shape has none.</param>
/// <param name="Indices">Three vertex indices for each triangle.</param>
/// <param name="Shape">The shape's textures and material.</param>
public sealed record MeshPart(string Name, ReadOnlyMemory<float> Positions, ReadOnlyMemory<float> Normals, ReadOnlyMemory<float> Uvs, ReadOnlyMemory<uint> Indices, NifShape Shape)
{
    /// <summary>The bones the shape is skinned to; empty when it is not skinned.</summary>
    public IReadOnlyList<string> Bones { get; init; } = [];

    /// <summary>For each vertex, its most heavily weighted bone as an index into <see cref="Bones"/>; empty when the shape is not skinned.</summary>
    public ReadOnlyMemory<ushort> VertexBones { get; init; }

    /// <summary>A vertex's most heavily weighted bone as an index into <see cref="Bones"/>; null when it has none or the mesh gives one past them.</summary>
    /// <param name="vertex">The vertex.</param>
    public int? BoneOf(uint vertex) => vertex < VertexBones.Length && VertexBones.Span[(int)vertex] is var bone && bone < Bones.Count ? bone : null;
}
