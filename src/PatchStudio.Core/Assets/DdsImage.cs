// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Pfim;

namespace PatchStudio.Core.Assets;

/// <param name="Width">In pixels.</param>
/// <param name="Height">In pixels.</param>
/// <param name="Bgra">Four bytes a pixel, blue first, rows top to bottom.</param>
public sealed record DdsImage(int Width, int Height, ReadOnlyMemory<byte> Bgra)
{
    /// <summary>The texture's dimensions, read from its header alone.</summary>
    /// <exception cref="InvalidDataException">The file is not a DDS texture.</exception>
    public static (int Width, int Height) Size(Stream dds)
    {
        Span<byte> header = stackalloc byte[20];
        if (dds.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) < header.Length || !header[..4].SequenceEqual("DDS "u8))
        {
            throw new InvalidDataException("Not a DDS texture.");
        }
        return (BitConverter.ToInt32(header[16..]), BitConverter.ToInt32(header[12..]));
    }

    /// <summary>The texture as BGRA pixels, no wider or taller than asked: the first mip level that fits, sampled down when none does.</summary>
    /// <exception cref="NotSupportedException">A pixel format this does not convert.</exception>
    public static DdsImage Decode(Stream dds, int maxSize = int.MaxValue)
    {
        using var image = Pfimage.FromStream(dds);
        var bytes = image.Format switch
        {
            ImageFormat.Rgba32 => 4,
            ImageFormat.Rgb24 => 3,
            ImageFormat.Rgb8 => 1,
            ImageFormat.R5g5b5 or ImageFormat.R5g6b5 or ImageFormat.R5g5b5a1 or ImageFormat.Rgba16 or ImageFormat.R16f or ImageFormat.R32f or _
                => throw new NotSupportedException($"Texture format {image.Format}"),
        };
        var (width, height, stride, offset) = (image.Width, image.Height, image.Stride, 0);
        if (Math.Max(width, height) > maxSize && image.MipMaps.FirstOrDefault(m => Math.Max(m.Width, m.Height) <= maxSize) is { Width: > 0 } level)
        {
            (width, height, stride, offset) = (level.Width, level.Height, level.Stride, level.DataOffset);
        }
        var scale = Math.Max(1, (int)Math.Ceiling(Math.Max(width, height) / (double)Math.Min(maxSize, Math.Max(width, height))));
        var (outWidth, outHeight) = (Math.Max(1, width / scale), Math.Max(1, height / scale));
        var data = image.Data;
        var bgra = new byte[outWidth * outHeight * 4];
        for (var y = 0; y < outHeight; y++)
        {
            for (var x = 0; x < outWidth; x++)
            {
                var from = offset + (y * scale * stride) + (x * scale * bytes);
                var to = ((y * outWidth) + x) * 4;
                // Pfim keeps 32 and 24 bit pixels in memory order blue, green, red
                if (bytes == 1)
                {
                    bgra[to] = bgra[to + 1] = bgra[to + 2] = data[from];
                }
                else
                {
                    Array.Copy(data, from, bgra, to, 3);
                }
                bgra[to + 3] = bytes == 4 ? data[from + 3] : (byte)255;
            }
        }
        return new DdsImage(outWidth, outHeight, bgra);
    }
}
