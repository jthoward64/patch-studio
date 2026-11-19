// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;

namespace PatchStudio.ViewModels.Models;

/// <summary>A shape to draw, with its textures ready to upload.</summary>
/// <param name="Part">Its triangles.</param>
/// <param name="Diffuse">Its colour texture, if found.</param>
/// <param name="Normal">Its normal map, if found.</param>
internal sealed record RenderPart(MeshPart Part, RgbaImage? Diffuse, RgbaImage? Normal)
{
    /// <summary>What the part holds in memory, its textures counted whole.</summary>
    public long Bytes => ((Part.Positions.Length + Part.Normals.Length + Part.Uvs.Length + Part.Indices.Length) * 4L) + (Part.VertexBones.Length * 2L)
        + (Diffuse?.Rgba.Length ?? 0) + (Normal?.Rgba.Length ?? 0);
}
