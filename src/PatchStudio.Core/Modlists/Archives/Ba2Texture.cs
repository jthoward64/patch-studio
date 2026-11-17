// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;

namespace PatchStudio.Core.Modlists.Archives;

/// <summary>A texture in a DX10 BA2: its size, mip levels, DXGI format, and the chunks holding its mips in order.</summary>
internal sealed record Ba2Texture(int Width, int Height, int Mips, uint Format, bool Cubemap, IReadOnlyList<Ba2Chunk> Chunks)
{
    private const uint Dx10 = 0x30315844; // "DX10"

    /// <summary>One entry: 24 bytes, then 24 bytes for each chunk.</summary>
    public static Ba2Texture Read(BinaryReader reader)
    {
        reader.ReadUInt32(); // name hash
        reader.ReadUInt32(); // extension
        reader.ReadUInt32(); // directory hash
        reader.ReadByte();
        var chunkCount = reader.ReadByte();
        reader.ReadUInt16(); // chunk header size
        var height = reader.ReadUInt16();
        var width = reader.ReadUInt16();
        var mips = reader.ReadByte();
        var format = reader.ReadByte();
        var cubemap = (reader.ReadUInt16() & 1) != 0;
        var chunks = new List<Ba2Chunk>(chunkCount);
        for (var i = 0; i < chunkCount; i++)
        {
            var offset = reader.ReadInt64();
            var packed = reader.ReadUInt32();
            var size = reader.ReadUInt32();
            reader.ReadUInt16(); // first mip
            reader.ReadUInt16(); // last mip
            reader.ReadUInt32(); // 0xBAADF00D
            chunks.Add(new Ba2Chunk(offset, packed, size));
        }
        return new Ba2Texture(width, height, Math.Max((int)mips, 1), format, cubemap, chunks);
    }

    /// <summary>The texture as a DDS file with a DX10 header, its chunks unpacked.</summary>
    public MemoryStream ToDds(Stream archive)
    {
        var dds = new MemoryStream();
        using (var writer = new BinaryWriter(dds, System.Text.Encoding.Latin1, leaveOpen: true))
        {
            writer.Write(0x20534444); // "DDS "
            writer.Write(124);
            writer.Write(0x1 | 0x2 | 0x4 | 0x1000 | 0x20000 | 0x80000);
            writer.Write(Height);
            writer.Write(Width);
            writer.Write(LinearSize());
            writer.Write(0);
            writer.Write(Mips);
            writer.Write(new byte[44]);
            writer.Write(32);
            writer.Write(0x4);
            writer.Write(Dx10);
            writer.Write(new byte[20]);
            writer.Write(0x1000 | (Mips > 1 || Cubemap ? 0x8 : 0) | (Mips > 1 ? 0x400000 : 0));
            writer.Write(Cubemap ? 0x200 | 0xFC00 : 0); // a cubemap with all six faces
            writer.Write(new byte[12]);
            writer.Write(Format);
            writer.Write(3); // a 2D texture
            writer.Write(Cubemap ? 0x4 : 0);
            writer.Write(1);
            writer.Write(0);
        }
        foreach (var chunk in Chunks)
        {
            archive.Position = chunk.Offset;
            var data = new byte[chunk.Packed == 0 ? chunk.Size : chunk.Packed];
            archive.ReadExactly(data);
            if (chunk.Packed == 0)
            {
                dds.Write(data);
            }
            else
            {
                using var inflater = new ZLibStream(new MemoryStream(data), CompressionMode.Decompress);
                inflater.CopyTo(dds);
            }
        }
        dds.Position = 0;
        return dds;
    }

    // block-compressed formats store 4x4 blocks of 8 or 16 bytes; the rest are taken as 4 bytes a pixel
    private int LinearSize() => Format switch
    {
        (>= 70 and <= 72) or (>= 79 and <= 81) => Math.Max(1, (Width + 3) / 4) * Math.Max(1, (Height + 3) / 4) * 8,
        (>= 73 and <= 78) or (>= 82 and <= 84) or (>= 94 and <= 99) => Math.Max(1, (Width + 3) / 4) * Math.Max(1, (Height + 3) / 4) * 16,
        _ => Width * Height * 4,
    };
}
