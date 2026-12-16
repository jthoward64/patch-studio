// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Manual.Shots;

/// <summary>A made-up leather texture, the same every time.</summary>
internal static class Leather
{
    /// <returns>A square 32-bit BGRA DDS file without smaller mip levels.</returns>
    public static byte[] Dds(int size)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("DDS "u8);
        writer.Write(124);
        // caps, height, width, pitch and pixel format are given
        writer.Write(0x1 | 0x2 | 0x4 | 0x8 | 0x1000);
        writer.Write(size);
        writer.Write(size);
        writer.Write(size * 4);
        writer.Write(0);
        writer.Write(1);
        writer.Write(new byte[44]);
        writer.Write(32);
        // uncompressed colour with alpha
        writer.Write(0x40 | 0x1);
        writer.Write(0);
        writer.Write(32);
        writer.Write(0x00FF0000);
        writer.Write(0x0000FF00);
        writer.Write(0x000000FF);
        writer.Write(0xFF000000);
        writer.Write(0x1000);
        writer.Write(new byte[16]);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var shade = 0.7f + (0.2f * Smooth(x, y, size, 8)) + (0.1f * Smooth(x, y, size, 64));
                writer.Write([(byte)(52 * shade), (byte)(86 * shade), (byte)(134 * shade), 255]);
            }
        }
        return stream.ToArray();
    }

    // noise at the corners of a grid, blended between them, and tiling
    private static float Smooth(int x, int y, int size, int cells)
    {
        var (fx, fy) = ((float)x * cells / size, (float)y * cells / size);
        var (cx, cy) = ((int)fx, (int)fy);
        var (tx, ty) = (fx - cx, fy - cy);
        float At(int i, int j) => Noise(i % cells, j % cells);
        return float.Lerp(float.Lerp(At(cx, cy), At(cx + 1, cy), tx), float.Lerp(At(cx, cy + 1), At(cx + 1, cy + 1), tx), ty);
    }

    private static float Noise(int x, int y)
    {
        var hash = unchecked(((uint)x * 374761393u) + ((uint)y * 668265263u));
        hash = unchecked((hash ^ (hash >> 13)) * 1274126177u);
        return (hash ^ (hash >> 16)) / (float)uint.MaxValue;
    }
}
