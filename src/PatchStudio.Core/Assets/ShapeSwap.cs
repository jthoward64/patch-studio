// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets;

/// <summary>
/// What an armor addon changes on its mesh's shapes: a Skyrim alternate texture gives a shape, by name, another texture set; a
/// Fallout 4 material swap gives every shape drawn with a material another.
/// </summary>
/// <param name="Shape">The shape's name; null when the swap goes by material.</param>
/// <param name="Material">The material replaced, as a shape names it; null when the swap goes by shape.</param>
/// <param name="Textures">The shape's new texture set, in the mesh's slot order; null to keep its own.</param>
/// <param name="NewMaterial">The material put in its place; null to keep the shape's own.</param>
public sealed record ShapeSwap(string? Shape, string? Material, IReadOnlyList<string>? Textures, string? NewMaterial)
{
    /// <summary>The shape as drawn after the swap; unchanged when the swap is not for it.</summary>
    /// <param name="shape">The shape as the mesh describes it.</param>
    public NifShape Apply(NifShape shape)
    {
        var matched = (Shape is not null && string.Equals(shape.Name, Shape, StringComparison.OrdinalIgnoreCase))
            || (Material is not null && shape.Material is { } own && string.Equals(MaterialKey(own), MaterialKey(Material), StringComparison.OrdinalIgnoreCase));
        if (!matched)
        {
            return shape;
        }
        // a material's own textures are drawn, not the mesh's
        return NewMaterial is not null ? shape with { Material = NewMaterial, Textures = Textures ?? [] } : shape with { Textures = Textures ?? shape.Textures };
    }

    /// <summary>The swap as a cache key part: equal for swaps that draw alike.</summary>
    public string Key => $"{Shape}:{Material}:{(Textures is null ? "" : string.Join(",", Textures))}:{NewMaterial}";

    // a material relative to Materials with forward slashes, as meshes and swaps name it either way
    private static string MaterialKey(string path)
    {
        var key = path.Replace('\\', '/').TrimStart('/');
        return key.StartsWith("materials/", StringComparison.OrdinalIgnoreCase) ? key["materials/".Length..] : key;
    }
}
