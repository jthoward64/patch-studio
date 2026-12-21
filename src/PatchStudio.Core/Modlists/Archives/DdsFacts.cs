// SPDX-FileCopyrightText: 2024-2026 wxMichael
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-2.0-or-later
// Ported from https://github.com/wxMichael/CollectiveModdingToolkit 78236f61f539fa89f25f3958675c3fdc712c7ddf: CollectiveModdingToolkit/Services/TextureChecker.cs

using System.Buffers.Binary;

namespace PatchStudio.Core.Modlists.Archives;

/// <summary>What a DDS texture's header says that decides whether the game can load it.</summary>
/// <param name="Width">Of the largest level.</param>
/// <param name="Height">Of the largest level.</param>
/// <param name="Compressed">Whether it is block-compressed.</param>
/// <param name="Cubemap">Whether it is flagged as a cubemap.</param>
/// <param name="Damaged">Whether it is a cubemap whose header lost its cube flags, or lists fewer than six faces.</param>
internal sealed record DdsFacts(uint Width, uint Height, bool Compressed, bool Cubemap, bool Damaged)
{
    private const uint MaxEdge = 16384; // the most Direct3D 11 creates
    private const uint CubeFlag = 0x200;
    private const uint AllFaces = 0xFC00;

    /// <summary>Whether the game can load a texture of this size.</summary>
    public bool Loads =>
        Width is > 0 and <= MaxEdge && Height is > 0 and <= MaxEdge && (!(Compressed || Cubemap) || (Whole(Width) && Whole(Height)));

    /// <param name="header">The file's first bytes, up to 148.</param>
    /// <param name="length">The file's length.</param>
    /// <returns>Null when it is not a DDS.</returns>
    public static DdsFacts? Of(ReadOnlySpan<byte> header, long length)
    {
        if (header.Length < 128 || !header[..4].SequenceEqual("DDS "u8))
        {
            return null;
        }
        var (caps, caps2) = (UInt(header, 108), UInt(header, 112));
        var extended = (UInt(header, 80) & 0x4) != 0 && header.Slice(84, 4).SequenceEqual("DX10"u8) && header.Length >= DdsLayout.Dx10HeaderLength;
        var extendedCube = extended && (UInt(header, 136) & 0x4) != 0;

        // the same texture as one plain face
        var plain = header.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(plain.AsSpan(112), caps2 & ~(CubeFlag | AllFaces));
        if (extended)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(plain.AsSpan(136), UInt(header, 136) & ~0x4u);
        }
        var face = DdsLayout.Of(plain);

        // Archive2 unpacks a cubemap with these flags written over caps, leaving caps2 empty
        var misplaced = caps2 == 0 && (caps & (CubeFlag | AllFaces)) == (CubeFlag | AllFaces)
            && (!extended || extendedCube) && face is not null && length - face.HeaderLength == face.Offset(face.Mips) * 6;
        var lacksFaces = !extended && (caps2 & CubeFlag) != 0 && (caps2 & AllFaces) != AllFaces;
        return new(UInt(header, 16), UInt(header, 12), face?.BlockBytes > 0, (caps2 & CubeFlag) != 0 || extendedCube, misplaced || lacksFaces);
    }

    /// <param name="file">A seekable stream at its start.</param>
    /// <returns>Null when it is not a DDS.</returns>
    public static DdsFacts? Read(Stream file)
    {
        Span<byte> header = stackalloc byte[DdsLayout.Dx10HeaderLength];
        return Of(header[..file.ReadAtLeast(header, header.Length, throwOnEndOfStream: false)], file.Length);
    }

    public static DdsFacts Of(Ba2Texture texture) =>
        new((uint)texture.Width, (uint)texture.Height, DdsLayout.BlockSize((int)texture.Format) > 0, texture.Cubemap, Damaged: false);

    // levels under one block are fine
    private static bool Whole(uint edge) => edge < 4 || edge % 4 == 0;

    private static uint UInt(ReadOnlySpan<byte> header, int at) => BinaryPrimitives.ReadUInt32LittleEndian(header[at..]);
}
