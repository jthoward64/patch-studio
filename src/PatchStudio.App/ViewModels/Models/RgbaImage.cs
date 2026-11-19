// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;

namespace PatchStudio.ViewModels.Models;

/// <summary>A texture as RGBA pixels, the order the 3D view uploads them in.</summary>
internal sealed record RgbaImage(int Width, int Height, ReadOnlyMemory<byte> Rgba)
{
    /// <returns>The decoded texture with its blue and red swapped, in an array of its own.</returns>
    public static RgbaImage Of(DdsImage image)
    {
        var rgba = image.Bgra.ToArray();
        for (var i = 0; i + 3 < rgba.Length; i += 4)
        {
            (rgba[i], rgba[i + 2]) = (rgba[i + 2], rgba[i]);
        }
        return new RgbaImage(image.Width, image.Height, rgba);
    }
}
