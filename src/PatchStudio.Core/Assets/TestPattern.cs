// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets;

/// <summary>A stand-in texture for one that is not shown.</summary>
public static class TestPattern
{
    private const int Squares = 16;

    /// <summary>A grey checkerboard, sixteen squares across and down.</summary>
    /// <param name="width">The texture it stands in for, in pixels.</param>
    /// <param name="height">The texture it stands in for, in pixels.</param>
    /// <param name="maxSize">The largest width or height wanted; the shape is kept.</param>
    public static DdsImage Checker(int width, int height, int maxSize = int.MaxValue)
    {
        var scale = Math.Max(1.0, Math.Max(width, height) / (double)maxSize);
        var (w, h) = (Math.Max(1, (int)(width / scale)), Math.Max(1, (int)(height / scale)));
        var bgra = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var light = ((x * Squares / w) + (y * Squares / h)) % 2 == 0;
                var shade = (byte)(light ? 0xB0 : 0x70);
                var at = ((y * w) + x) * 4;
                (bgra[at], bgra[at + 1], bgra[at + 2], bgra[at + 3]) = (shade, shade, shade, 0xFF);
            }
        }
        return new DdsImage(w, h, bgra);
    }
}
