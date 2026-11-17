// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp;
using NiflySharp.Blocks;
using NiflySharp.Interfaces;

namespace PatchStudio.Core.Assets;

/// <param name="Name">The shape's name in the mesh.</param>
/// <param name="Textures">Its texture set, diffuse then normal map and the rest, relative to <c>Textures</c>; empty when it has none.</param>
/// <param name="Material">A Fallout 4 material file the shader names instead of a texture set.</param>
public sealed record NifShape(string Name, IReadOnlyList<string> Textures, string? Material);

public static class NifShapes
{
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static IReadOnlyList<NifShape> Read(Stream nif)
    {
        var file = new NifFile();
        if (file.Load(nif, new NifFileLoadOptions()) != 0)
        {
            throw new InvalidDataException("The mesh does not parse.");
        }
        return
        [
            .. file.GetShapes().Select(shape =>
            {
                var shader = file.GetShader(shape);
                IReadOnlyList<string> textures = shader is { HasTextureSet: true } && file.GetBlock<BSShaderTextureSet>(shader.TextureSetRef) is { } set
                    ? [.. set.Textures.Select(t => t.Content ?? "")]
                    : [];
                var material = (shader as INiNamed)?.Name?.String is { } named && named.EndsWith(".bgsm", StringComparison.OrdinalIgnoreCase) ? named : null;
                return new NifShape(shape.Name?.String ?? "", textures, material);
            }),
        ];
    }
}
