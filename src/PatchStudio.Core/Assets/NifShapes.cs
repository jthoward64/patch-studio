// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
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
        var type = shader?.ShaderType_SK_FO4;
        return new NifShape(shape.Name?.String ?? "", textures, material, alpha, type == BSLightingShaderType.SkinTint, Drawn: shader is not null && !hidden && shader is not BSLightingShaderProperty { Alpha: <= 0 }, Hair: type == BSLightingShaderType.HairTint)
        {
            FaceTint = type == BSLightingShaderType.FaceTint,
            Tint = TintOf(shader as BSLightingShaderProperty, type),
        };
    }

    // a black tint is left to the game, which gives the actor's own colour at runtime
    private static Vector3? TintOf(BSLightingShaderProperty? shader, BSLightingShaderType? type)
    {
        var colour = (shader, type) switch
        {
            ({ } s, BSLightingShaderType.SkinTint) => s.SkinTintColor,
            ({ } s, BSLightingShaderType.HairTint) => s.HairTintColor,
            _ => default,
        };
        return colour.R != 0 || colour.G != 0 || colour.B != 0 ? new Vector3(colour.R, colour.G, colour.B) : null;
    }
}
