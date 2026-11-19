// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class DdsImageTests
{
    [Theory]
    [InlineData(4, 4, 10)]
    [InlineData(2, 2, 20)]
    [InlineData(1, 1, 30)]
    public void DecodesTheFirstMipLevelThatFits(int maxSize, int size, byte blue)
    {
        using var dds = new MemoryStream(Uncompressed([(4, 10), (2, 20), (1, 30)]));

        var image = DdsImage.Decode(dds, maxSize);

        (image.Width, image.Height).ShouldBe((size, size));
        image.Bgra.ToArray().Take(4).ShouldBe([blue, 1, 2, 255]);
    }

    [Fact]
    public void ReadsTheSizeFromTheHeaderAlone()
    {
        using var dds = new MemoryStream();
        using (var writer = new BinaryWriter(dds, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("DDS "u8);
            writer.Write(124);
            writer.Write(0x1 | 0x2 | 0x4 | 0x1000);
            writer.Write(256);
            writer.Write(512);
        }
        dds.Position = 0;

        DdsImage.Size(dds).ShouldBe((512, 256));
    }

    [Fact]
    public void RejectsAFileThatIsNotATexture() =>
        Should.Throw<ProblemException>(() => DdsImage.Size(new MemoryStream("not a texture at all"u8.ToArray()))).Problem.ShouldBe(new UnreadableFile(null, FileKind.Dds, FileFault.WrongFormat));

    // a 32-bit BGRA DDS with square mip levels, each filled with one colour
    private static byte[] Uncompressed((int Size, byte Blue)[] levels)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("DDS "u8);
        writer.Write(124);
        writer.Write(0x1 | 0x2 | 0x4 | 0x1000 | 0x20000);
        writer.Write(levels[0].Size);
        writer.Write(levels[0].Size);
        writer.Write(levels[0].Size * 4);
        writer.Write(0);
        writer.Write(levels.Length);
        writer.Write(new byte[44]);
        writer.Write(32);
        writer.Write(0x40 | 0x1);
        writer.Write(0);
        writer.Write(32);
        writer.Write(0x00FF0000);
        writer.Write(0x0000FF00);
        writer.Write(0x000000FF);
        writer.Write(unchecked((int)0xFF000000));
        writer.Write(0x1000 | 0x8 | 0x400000);
        writer.Write(new byte[16]);
        foreach (var (size, blue) in levels)
        {
            for (var i = 0; i < size * size; i++)
            {
                writer.Write([blue, 1, 2, 255]);
            }
        }
        return stream.ToArray();
    }
}
