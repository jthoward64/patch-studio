// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PatchStudio.Core.Assets.Swf;

namespace PatchStudio.Views.Previews;

/// <summary>A SWF's bitmaps as bitmaps to draw.</summary>
internal static class SwfBitmaps
{
    /// <summary>The bitmap with its colour transform applied; an encoded image is decoded as it is, its alpha and tint left out.</summary>
    public static Bitmap Of(SwfBitmap bitmap, SwfColorTransform tint) => bitmap switch
    {
        SwfPixels pixels => Pixels(pixels, tint),
        SwfEncodedImage encoded => Decoded(encoded),
    };

    private static WriteableBitmap Pixels(SwfPixels pixels, SwfColorTransform tint)
    {
        var data = pixels.Bgra.ToArray();
        if (!tint.IsIdentity)
        {
            Tint(data, tint);
        }
        var bitmap = new WriteableBitmap(new PixelSize(pixels.Width, pixels.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var buffer = bitmap.Lock();
        for (var y = 0; y < pixels.Height; y++)
        {
            Marshal.Copy(data, y * pixels.Width * 4, buffer.Address + (y * buffer.RowBytes), pixels.Width * 4);
        }
        return bitmap;
    }

    private static Bitmap Decoded(SwfEncodedImage encoded)
    {
        using var stream = new MemoryStream(encoded.Data.ToArray());
        return new Bitmap(stream);
    }

    // premultiplied pixels: each colour is taken back to straight alpha, transformed, and multiplied again
    private static void Tint(byte[] bgra, SwfColorTransform tint)
    {
        for (var i = 0; i < bgra.Length; i += 4)
        {
            var a = bgra[i + 3];
            var straight = a == 0
                ? new SwfColor(0, 0, 0, 0)
                : new SwfColor((byte)(bgra[i + 2] * 255 / a), (byte)(bgra[i + 1] * 255 / a), (byte)(bgra[i] * 255 / a), a);
            var tinted = tint.Apply(straight);
            (bgra[i], bgra[i + 1], bgra[i + 2], bgra[i + 3]) = ((byte)(tinted.B * tinted.A / 255), (byte)(tinted.G * tinted.A / 255), (byte)(tinted.R * tinted.A / 255), tinted.A);
        }
    }
}
