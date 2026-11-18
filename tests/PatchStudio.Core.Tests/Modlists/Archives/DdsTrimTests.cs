// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using BCnEncoder.Encoder;
using BCnEncoder.Shared;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Modlists.Archives;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Archives;

public sealed class DdsTrimTests
{
    [Theory]
    [InlineData(CompressionFormat.Bc1, false, 16)]
    [InlineData(CompressionFormat.Bc3, false, 16)]
    [InlineData(CompressionFormat.Bc7, false, 16)]
    [InlineData(CompressionFormat.Bc7, false, 5)]
    [InlineData(CompressionFormat.Bc7, true, 16)]
    [InlineData(CompressionFormat.Bc7, true, 1)]
    [InlineData(CompressionFormat.Bgra, false, 16)]
    [InlineData(CompressionFormat.Bgra, true, 7)]
    public void DecodesAsTheWholeFileDoesWithoutReadingTheLargerLevels(CompressionFormat format, bool dx10, int maxSize)
    {
        var dds = Encoded(format, dx10, 48, 20);

        var trimmed = DdsTrim.From(new MemoryStream(dds), maxSize);

        trimmed.Length.ShouldBeLessThan(dds.Length);
        Pixels(trimmed, maxSize).ShouldBe(Pixels(new MemoryStream(dds), maxSize));
    }

    [Fact]
    public void KeepsAWholeFileWhoseLargestLevelFits()
    {
        var dds = Encoded(CompressionFormat.Bc7, false, 48, 20);

        DdsTrim.From(new MemoryStream(dds), 64).ToArray().ShouldBe(dds);
    }

    [Fact]
    public void KeepsAWholeCubemap()
    {
        var dds = Encoded(CompressionFormat.Bc7, false, 48, 20);
        dds[113] |= 0x02; // DDSCAPS2_CUBEMAP, 0x200

        DdsTrim.From(new MemoryStream(dds), 4).ToArray().ShouldBe(dds);
    }

    [Fact]
    public void KeepsWhatIsNotATexture() =>
        DdsTrim.From(new MemoryStream("not a texture at all"u8.ToArray()), 4).ToArray().ShouldBe("not a texture at all"u8.ToArray());

    [Fact]
    public void ReadsABa2TextureFromTheChunkHoldingTheLevelAsked()
    {
        var dds = Encoded(CompressionFormat.Bc7, true, 32, 32);
        var file = BCnEncoder.Shared.ImageFiles.DdsFile.Load(new MemoryStream(dds));
        var levels = file.Faces[0].MipMaps.Select(m => m.Data).ToList();
        using var tree = new TempTree();
        var path = tree.Path("textures.ba2");
        // mips 0, 1, and 2 on; chunk 0 the wrong length, so reading it would shift every level after it
        TestBa2.WriteChunkedTexture(path, @"Textures\a_d.dds", 32, 32, 98, [(0, 0, new byte[3]), (1, 1, levels[1]), (2, levels.Count - 1, [.. levels.Skip(2).SelectMany(l => l)])]);

        var trimmed = new Ba2Archive(path).OpenTexture("textures/a_d.dds", 8);

        Pixels(trimmed, 8).ShouldBe(Pixels(new MemoryStream(dds), 8));
    }

    private static byte[] Pixels(Stream dds, int maxSize)
    {
        var image = DdsImage.Decode(dds, maxSize);
        return [(byte)image.Width, (byte)image.Height, .. image.Bgra.ToArray()];
    }

    // a DDS of the format with every mip level, its pixels varying
    private static byte[] Encoded(CompressionFormat format, bool dx10, int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)(((uint)(i + 1) * 2654435761u) >> 24);
        }
        var encoder = new BcEncoder(format);
        encoder.OutputOptions.GenerateMipMaps = true;
        encoder.OutputOptions.Quality = CompressionQuality.Fast;
        encoder.OutputOptions.DdsPreferDxt10Header = dx10;
        var file = encoder.EncodeToDds(pixels, width, height, PixelFormat.Rgba32);
        using var stream = new MemoryStream();
        file.Write(stream);
        return stream.ToArray();
    }
}
