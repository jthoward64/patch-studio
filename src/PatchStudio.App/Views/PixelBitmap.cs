// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace PatchStudio.Views;

/// <summary>Pixels as a bitmap to draw.</summary>
internal static class PixelBitmap
{
    /// <param name="width">In pixels.</param>
    /// <param name="height">In pixels.</param>
    /// <param name="data">Four bytes a pixel, rows without gaps.</param>
    /// <param name="format">The order of the four.</param>
    /// <param name="alpha">Whether the colours are multiplied by it.</param>
    public static WriteableBitmap Of(int width, int height, ReadOnlyMemory<byte> data, PixelFormat format, AlphaFormat alpha)
    {
        var bitmap = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), format, alpha);
        using var buffer = bitmap.Lock();
        var row = width * 4;
        var pixels = MemoryMarshal.TryGetArray(data, out var segment) ? segment : new ArraySegment<byte>(data.ToArray());
        for (var y = 0; y < height; y++)
        {
            Marshal.Copy(pixels.Array!, pixels.Offset + (y * row), buffer.Address + (y * buffer.RowBytes), row);
        }
        return bitmap;
    }
}
