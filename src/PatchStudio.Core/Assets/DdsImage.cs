// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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
            throw new ProblemException(new UnreadableFile(null, FileKind.Dds, FileFault.WrongFormat));
        }
        return (BitConverter.ToInt32(header[16..]), BitConverter.ToInt32(header[12..]));
    }

    /// <summary>The texture as BGRA pixels, no wider or taller than asked: the first mip level that fits, alone decoded, sampled down when none does.</summary>
    public static DdsImage Decode(Stream dds, int maxSize = int.MaxValue) => Decode(BCnEncoder.Shared.ImageFiles.DdsFile.Load(dds), maxSize);

    internal static DdsImage Decode(BCnEncoder.Shared.ImageFiles.DdsFile file, int maxSize)
    {
        var decoder = new BCnEncoder.Decoder.BcDecoder();
        var format = decoder.GetFormat(file);
        var level = DdsLevels.Pick(file, maxSize);
        var (width, height) = ((int)level.Width, (int)level.Height);
        var pixels = decoder.DecodeRaw(level.Data, width, height, format);
        var scale = Math.Max(1, (int)Math.Ceiling(Math.Max(width, height) / (double)Math.Min(maxSize, Math.Max(width, height))));
        var (outWidth, outHeight) = (Math.Max(1, width / scale), Math.Max(1, height / scale));
        var bgra = new byte[outWidth * outHeight * 4];
        for (var y = 0; y < outHeight; y++)
        {
            for (var x = 0; x < outWidth; x++)
            {
                var pixel = pixels[(y * scale * width) + (x * scale)];
                var to = ((y * outWidth) + x) * 4;
                (bgra[to], bgra[to + 1], bgra[to + 2], bgra[to + 3]) = (pixel.b, pixel.g, pixel.r, pixel.a);
            }
        }
        return new DdsImage(outWidth, outHeight, bgra);
    }
}
