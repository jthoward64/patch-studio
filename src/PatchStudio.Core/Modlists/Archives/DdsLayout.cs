// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;

namespace PatchStudio.Core.Modlists.Archives;

/// <summary>Where a plain 2D DDS texture's mip levels lie: one face, levels largest first, each packed tight.</summary>
/// <param name="Width">Of the largest level.</param>
/// <param name="Height">Of the largest level.</param>
/// <param name="Mips">How many levels.</param>
/// <param name="HeaderLength">128, or 148 with a DX10 header.</param>
/// <param name="BlockBytes">Bytes in each 4 by 4 block; 0 when not block-compressed.</param>
/// <param name="PixelBytes">Bytes in each pixel when not block-compressed.</param>
internal sealed record DdsLayout(int Width, int Height, int Mips, int HeaderLength, int BlockBytes, int PixelBytes)
{
    public const int Dx10HeaderLength = 148;
    private const int PlainHeaderLength = 128;

    /// <summary>The layout a header describes; null for one not laid out as here: a cubemap, array or volume, or an uncommon pixel format.</summary>
    /// <param name="header">The file's first bytes, at least 128.</param>
    public static DdsLayout? Of(ReadOnlySpan<byte> header)
    {
        if (header.Length < PlainHeaderLength || !header[..4].SequenceEqual("DDS "u8))
        {
            return null;
        }
        var (height, width, mips, pixelFlags, bits, caps2) = (Int(header, 12), Int(header, 16), Int(header, 28), Int(header, 80), Int(header, 88), Int(header, 112));
        var fourCc = header.Slice(84, 4);
        if ((caps2 & (0x200 | 0x200000)) != 0 || width <= 0 || height <= 0)
        {
            return null;
        }
        // the count is read whether or not its flag is set, as BCnEncoder reads it
        mips = Math.Max(mips, 1);
        if ((pixelFlags & 0x4) == 0)
        {
            return (pixelFlags & 0x40) != 0 && bits == 32 ? new DdsLayout(width, height, mips, PlainHeaderLength, 0, 4) : null;
        }
        if (!fourCc.SequenceEqual("DX10"u8))
        {
            var block = fourCc switch
            {
                _ when fourCc.SequenceEqual("DXT1"u8) || fourCc.SequenceEqual("ATI1"u8) || fourCc.SequenceEqual("BC4U"u8) || fourCc.SequenceEqual("BC4S"u8) => 8,
                _ when fourCc.SequenceEqual("DXT2"u8) || fourCc.SequenceEqual("DXT3"u8) || fourCc.SequenceEqual("DXT4"u8) || fourCc.SequenceEqual("DXT5"u8)
                    || fourCc.SequenceEqual("ATI2"u8) || fourCc.SequenceEqual("BC5U"u8) || fourCc.SequenceEqual("BC5S"u8) => 16,
                _ => 0,
            };
            return block > 0 ? new DdsLayout(width, height, mips, PlainHeaderLength, block, 0) : null;
        }
        // a plain 2D texture, not a cube, not an array
        if (header.Length < Dx10HeaderLength || Int(header, 132) != 3 || (Int(header, 136) & 0x4) != 0 || Int(header, 140) > 1)
        {
            return null;
        }
        var format = Int(header, 128);
        return BlockSize(format) is > 0 and var size ? new DdsLayout(width, height, mips, Dx10HeaderLength, size, 0)
            : format is 28 or 29 or 87 or 88 or 91 or 93 ? new DdsLayout(width, height, mips, Dx10HeaderLength, 0, 4)
            : null;
    }

    /// <summary>Bytes in each 4 by 4 block of a DXGI format; 0 for one not block-compressed.</summary>
    public static int BlockSize(int format) => format switch
    {
        (>= 70 and <= 72) or (>= 79 and <= 81) => 8,
        (>= 73 and <= 78) or (>= 82 and <= 84) or (>= 94 and <= 99) => 16,
        _ => 0,
    };

    private static int Int(ReadOnlySpan<byte> header, int at) => BinaryPrimitives.ReadInt32LittleEndian(header[at..]);

    /// <summary>The first mip level no wider or taller than asked, else the smallest.</summary>
    public static int Level(int width, int height, int mips, int maxSize)
    {
        for (var i = 0; i < mips; i++)
        {
            if (Math.Max(Math.Max(1, width >> i), Math.Max(1, height >> i)) <= maxSize)
            {
                return i;
            }
        }
        return mips - 1;
    }

    /// <summary>A level's size in bytes.</summary>
    public long Size(int level)
    {
        var (width, height) = (Math.Max(1, Width >> level), Math.Max(1, Height >> level));
        return BlockBytes > 0 ? (long)((width + 3) / 4) * ((height + 3) / 4) * BlockBytes : (long)width * height * PixelBytes;
    }

    /// <summary>Where a level starts, counted from the end of the header.</summary>
    public long Offset(int level)
    {
        long offset = 0;
        for (var i = 0; i < level; i++)
        {
            offset += Size(i);
        }
        return offset;
    }

    /// <summary>The header of the same texture with its larger levels gone, the given level now the first.</summary>
    /// <param name="header">The file's header, at least <see cref="HeaderLength"/> bytes.</param>
    /// <param name="level">The level to start from.</param>
    public byte[] HeaderFrom(ReadOnlySpan<byte> header, int level)
    {
        var trimmed = header[..HeaderLength].ToArray();
        var (width, height) = (Math.Max(1, Width >> level), Math.Max(1, Height >> level));
        var pitch = (BinaryPrimitives.ReadInt32LittleEndian(trimmed.AsSpan(8)) & 0x8) != 0 && BlockBytes == 0 ? width * PixelBytes : Size(level);
        BinaryPrimitives.WriteInt32LittleEndian(trimmed.AsSpan(12), height);
        BinaryPrimitives.WriteInt32LittleEndian(trimmed.AsSpan(16), width);
        BinaryPrimitives.WriteInt32LittleEndian(trimmed.AsSpan(20), (int)Math.Min(pitch, int.MaxValue));
        BinaryPrimitives.WriteInt32LittleEndian(trimmed.AsSpan(28), Mips - level);
        return trimmed;
    }
}
