// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using BCnEncoder.Encoder;
using BCnEncoder.Shared;
using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class AlphaMapTests
{
    [Theory]
    [InlineData(CompressionFormat.Bc1WithAlpha, 64)]
    [InlineData(CompressionFormat.Bc2, 64)]
    [InlineData(CompressionFormat.Bc3, 64)]
    [InlineData(CompressionFormat.Bc7, 64)]
    [InlineData(CompressionFormat.Bc7, 16)]
    [InlineData(CompressionFormat.Bgra, 64)]
    [InlineData(CompressionFormat.Bgra, 16)]
    public void ReadsTheSameAlphaAsTheWholeTextureDecoded(CompressionFormat format, int maxSize)
    {
        var dds = Encoded(format, 64, 32);

        var alpha = AlphaMap.Read(new MemoryStream(dds), maxSize);
        var image = DdsImage.Decode(new MemoryStream(dds), maxSize);

        (alpha.Width, alpha.Height).ShouldBe((image.Width, image.Height));
        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                alpha.At(x, y).ShouldBe(image.Bgra.Span[(((y * image.Width) + x) * 4) + 3], $"at {x}, {y}");
            }
        }
    }

    [Fact]
    public void KeepsBlockCompressedAlphaCompressed() =>
        AlphaMap.Read(new MemoryStream(Encoded(CompressionFormat.Bc7, 8, 8)), 64).ShouldBeOfType<BlockAlpha>();

    // a DDS of the format with mip levels, its alpha varying pixel to pixel
    private static byte[] Encoded(CompressionFormat format, int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)(((uint)(i + 1) * 2654435761u) >> 24);
        }
        var encoder = new BcEncoder(format);
        encoder.OutputOptions.GenerateMipMaps = true;
        encoder.OutputOptions.Quality = CompressionQuality.Fast;
        var file = encoder.EncodeToDds(pixels, width, height, PixelFormat.Rgba32);
        using var stream = new MemoryStream();
        file.Write(stream);
        return stream.ToArray();
    }
}
