// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>Reads DefineBitsLossless and DefineBitsJPEG2 and 3, after the character ID.</summary>
internal static class SwfBitmapReader
{
    /// <param name="bits">The tag after its character ID.</param>
    /// <param name="alpha">DefineBitsLossless2, whose colours have premultiplied alpha.</param>
    public static SwfPixels Lossless(SwfBits bits, bool alpha)
    {
        var format = bits.U8();
        var (width, height) = ((int)bits.U16(), (int)bits.U16());
        var colors = format == 3 ? bits.U8() + 1 : 0;
        var data = Inflate(bits.Rest);
        var bgra = new byte[width * height * 4];
        switch (format)
        {
            case 3:
                var entry = alpha ? 4 : 3;
                var stride = (width + 3) & ~3;
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var index = At(data, (colors * entry) + (y * stride) + x);
                        // an index past the palette is transparent, or black without alpha
                        var (r, g, b, a) = index < colors
                            ? (At(data, index * entry), At(data, (index * entry) + 1), At(data, (index * entry) + 2), alpha ? At(data, (index * entry) + 3) : (byte)255)
                            : ((byte)0, (byte)0, (byte)0, alpha ? (byte)0 : (byte)255);
                        Set(bgra, (y * width) + x, r, g, b, a);
                    }
                }
                break;
            case 4:
                var rowBytes = ((width * 2) + 3) & ~3;
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var at = (y * rowBytes) + (x * 2);
                        var pixel = (At(data, at) << 8) | At(data, at + 1);
                        Set(bgra, (y * width) + x, Five(pixel >> 10), Five(pixel >> 5), Five(pixel), 255);
                    }
                }
                break;
            case 5:
                for (var i = 0; i < width * height; i++)
                {
                    Set(bgra, i, At(data, (i * 4) + 1), At(data, (i * 4) + 2), At(data, (i * 4) + 3), alpha ? At(data, i * 4) : (byte)255);
                }
                break;
            default:
                throw new ProblemException(new UnreadableFile(null, FileKind.Swf, FileFault.UnknownBitmapFormat, format));
        }
        return new SwfPixels(width, height, bgra);
    }

    /// <param name="bits">The tag after its character ID.</param>
    /// <param name="alpha">DefineBitsJPEG3, whose JPEG may carry alpha after it.</param>
    public static SwfEncodedImage Encoded(SwfBits bits, bool alpha)
    {
        var length = alpha ? (int)bits.U32() : int.MaxValue;
        var rest = bits.Rest;
        var image = rest[..Math.Min(length, rest.Length)];
        // SWFs before version 8 could put an end and a start marker before the JPEG's own start
        if (image.Span.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD9, 0xFF, 0xD8]))
        {
            image = image[4..];
        }
        var alphaData = alpha && length < rest.Length ? Inflate(rest[length..]) : null;
        return new SwfEncodedImage(image, alphaData);
    }

    private static byte[] Inflate(ReadOnlyMemory<byte> data)
    {
        using var input = new MemoryStream(data.ToArray());
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        zlib.CopyTo(output);
        return output.ToArray();
    }

    private static byte At(byte[] data, int index) =>
        index < data.Length ? data[index] : throw new ProblemException(new UnreadableFile(null, FileKind.Swf, FileFault.BitmapTooShort));

    private static byte Five(int value) => (byte)((((value & 0x1F) * 255) + 15) / 31);

    private static void Set(byte[] bgra, int pixel, byte r, byte g, byte b, byte a) =>
        (bgra[pixel * 4], bgra[(pixel * 4) + 1], bgra[(pixel * 4) + 2], bgra[(pixel * 4) + 3]) = (b, g, r, a);
}
