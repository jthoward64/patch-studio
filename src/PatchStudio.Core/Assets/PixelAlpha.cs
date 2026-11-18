// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets;

/// <summary>Alpha decoded for every pixel.</summary>
/// <param name="width">In pixels.</param>
/// <param name="height">In pixels.</param>
/// <param name="alpha">A byte for each pixel, row by row.</param>
public sealed class PixelAlpha(int width, int height, ReadOnlyMemory<byte> alpha) : AlphaMap(width, height)
{
    public override long Bytes => alpha.Length;

    public override byte At(int x, int y) => alpha.Span[(y * Width) + x];

    /// <summary>The alpha of a decoded texture.</summary>
    public static PixelAlpha Of(DdsImage image)
    {
        var bgra = image.Bgra.Span;
        var alpha = new byte[image.Width * image.Height];
        for (var i = 0; i < alpha.Length; i++)
        {
            alpha[i] = bgra[(i * 4) + 3];
        }
        return new PixelAlpha(image.Width, image.Height, alpha);
    }
}
