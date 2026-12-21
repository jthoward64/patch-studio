// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets;

/// <summary>A Fallout 4 material file (<c>.bgsm</c>, or <c>.bgem</c> for effects), read up to its texture names as Outfit Studio reads it (<c>MaterialFile::Read</c>).</summary>
/// <param name="Diffuse">The colour texture, relative to <c>Textures</c>; an effect material's base texture.</param>
/// <param name="Normal">The normal map, relative to <c>Textures</c>.</param>
/// <param name="Alpha">The shape's alpha, as the material sets it.</param>
public sealed record BgsmMaterial(string? Diffuse, string? Normal, ShapeAlpha Alpha)
{
    /// <returns>Null when it is not a material file or ends early.</returns>
    /// <param name="stream">The file.</param>
    public static BgsmMaterial? Read(Stream stream) =>
        MaterialFile.Read(stream) is { Textures.Count: >= 4 } material ? new(material.Textures[0], material.Textures[material.Effect ? 3 : 1], material.Alpha) : null;
}
