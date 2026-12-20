// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.ViewModels.Models;

/// <summary>A shape's colour texture with its tints taken in, as Outfit Studio draws them.</summary>
internal static class ShapeTints
{
    /// <param name="diffuse">The colour texture.</param>
    /// <param name="faceTint">A face tint texture, blended over by its alpha at twice its colour; null for none.</param>
    /// <param name="colour">A skin or hair tint colour the colour is multiplied by; null for none.</param>
    /// <returns>The texture itself when there is nothing to take in, else a copy with both.</returns>
    public static RgbaImage Apply(RgbaImage diffuse, RgbaImage? faceTint, Vector3? colour)
    {
        if (faceTint is null && colour is null)
        {
            return diffuse;
        }
        var rgba = diffuse.Rgba.ToArray();
        var tint = faceTint is null ? default : faceTint.Rgba.Span;
        var multiply = colour ?? Vector3.One;
        for (var y = 0; y < diffuse.Height; y++)
        {
            for (var x = 0; x < diffuse.Width; x++)
            {
                var i = ((y * diffuse.Width) + x) * 4;
                var c = new Vector3(rgba[i], rgba[i + 1], rgba[i + 2]) * multiply;
                if (faceTint is not null)
                {
                    // the tint is sampled where the colour texture is, whatever their sizes
                    var t = ((y * faceTint.Height / diffuse.Height * faceTint.Width) + (x * faceTint.Width / diffuse.Width)) * 4;
                    var blended = c * new Vector3(tint[t], tint[t + 1], tint[t + 2]) * (2f / 255f);
                    c = Vector3.Lerp(c, blended, tint[t + 3] / 255f);
                }
                c = Vector3.Clamp(c, Vector3.Zero, new Vector3(255));
                (rgba[i], rgba[i + 1], rgba[i + 2]) = ((byte)MathF.Round(c.X), (byte)MathF.Round(c.Y), (byte)MathF.Round(c.Z));
            }
        }
        return diffuse with { Rgba = rgba };
    }
}
