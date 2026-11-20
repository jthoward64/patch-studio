// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp;
using NiflySharp.Blocks;
using NiflySharp.Enums;
using NiflySharp.Interfaces;

namespace PatchStudio.Core.Assets;

public static class NifShapes
{
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static IReadOnlyList<NifShape> Read(Stream nif) => Read(NifFiles.Load(nif));

    /// <param name="file">The mesh, parsed.</param>
    public static IReadOnlyList<NifShape> Read(NifFile file) => [.. file.GetShapes().Select(shape => Describe(file, shape))];

    /// <summary>A shape's name, texture set and material file.</summary>
    public static NifShape Describe(NifFile file, INiShape shape)
    {
        var shader = file.GetShader(shape);
        IReadOnlyList<string> textures = shader is { HasTextureSet: true } && file.GetBlock(shader.TextureSetRef) is { } set
            ? [.. set.Textures.Select(t => t.Content ?? "")]
            : [];
        var material = (shader as INiNamed)?.Name?.String is { } named && (named.EndsWith(".bgsm", StringComparison.OrdinalIgnoreCase) || named.EndsWith(".bgem", StringComparison.OrdinalIgnoreCase)) ? named : null;
        var alpha = shape.HasAlphaProperty && file.GetBlock<NiAlphaProperty>(shape.AlphaPropertyRef) is { } a
            ? new ShapeAlpha(a.Flags.AlphaBlend, a.Flags.AlphaTest, a.Threshold)
            : null;
        // bit 0 of an object's flags hides it; newer files keep the flags in 32 bits, older in 16; a lighting shader's alpha of 0 hides it too
        var hidden = ((shape.Flags_ui | shape.Flags_us) & 1) != 0;
        return new NifShape(shape.Name?.String ?? "", textures, material, alpha, shader?.ShaderType_SK_FO4 == BSLightingShaderType.SkinTint, Drawn: shader is not null && !hidden && shader is not BSLightingShaderProperty { Alpha: <= 0 }, Hair: shader?.ShaderType_SK_FO4 == BSLightingShaderType.HairTint);
    }
}
