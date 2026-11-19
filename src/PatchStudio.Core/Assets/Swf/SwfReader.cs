// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>Reads a SWF's characters and timeline; scripts, text, sounds and buttons are left out.</summary>
internal static class SwfReader
{
    public static SwfMovie Read(Stream swf)
    {
        Span<byte> header = stackalloc byte[8];
        if (swf.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) < header.Length)
        {
            throw new ProblemException(new UnreadableFile(null, FileKind.Swf, FileFault.WrongFormat));
        }
        var bytes = header[..3] switch
        {
            [(byte)'F', (byte)'W', (byte)'S'] => ReadAll(swf),
            [(byte)'C', (byte)'W', (byte)'S'] => Inflate(swf),
            [(byte)'Z', (byte)'W', (byte)'S'] => throw new ProblemException(new UnreadableFile(null, FileKind.Swf, FileFault.LzmaCompressed)),
            _ => throw new ProblemException(new UnreadableFile(null, FileKind.Swf, FileFault.WrongFormat)),
        };
        var length = (int)BinaryPrimitives.ReadUInt32LittleEndian(header[4..]) - 8;
        var bits = new SwfBits(bytes.AsMemory(0, Math.Min(Math.Max(length, 0), bytes.Length)));
        bits.Rect();
        bits.U16();
        bits.U16();
        var characters = new Dictionary<ushort, SwfCharacter>();
        var classes = new Dictionary<string, ushort>(StringComparer.Ordinal);
        var timeline = Timeline(bits, characters, [], classes);
        return new SwfMovie(characters, timeline, classes, length + 8L);
    }

    private static SwfTimeline Timeline(
        SwfBits bits, Dictionary<ushort, SwfCharacter> characters, Dictionary<ushort, SwfBitmap> bitmaps, Dictionary<string, ushort> classes)
    {
        var frames = new List<IReadOnlyList<SwfDisplayOp>>();
        var current = new List<SwfDisplayOp>();
        var labels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        while (!bits.AtEnd)
        {
            var code = bits.U16();
            var length = code & 0x3F;
            if (length == 0x3F)
            {
                length = (int)bits.U32();
            }
            // a tag running past its sprite or file ends that timeline, keeping what was read
            if (length > bits.Rest.Length)
            {
                return End(frames, current, labels);
            }
            var tag = bits.Tag(length);
            switch (code >> 6)
            {
                case 0:
                    return End(frames, current, labels);
                case 1:
                    frames.Add(current);
                    current = [];
                    break;
                case 2 or 22 or 32 or 83:
                    var shape = tag.U16();
                    characters[shape] = SwfShapeReader.Read(tag, (code >> 6) switch { 2 => 1, 22 => 2, 32 => 3, _ => 4 }, bitmaps);
                    break;
                case 20 or 36:
                    bitmaps[tag.U16()] = SwfBitmapReader.Lossless(tag, code >> 6 == 36);
                    break;
                case 21 or 35:
                    bitmaps[tag.U16()] = SwfBitmapReader.Encoded(tag, code >> 6 == 35);
                    break;
                case 4:
                    var (character, depth) = (tag.U16(), tag.U16());
                    var matrix = Pixels(tag.Matrix());
                    current.Add(new SwfPlace(depth, false, character, matrix, tag.AtEnd ? null : tag.ColorTransform(false), null));
                    break;
                case 26 or 70:
                    current.Add(Place(tag, code >> 6 == 70));
                    break;
                case 5:
                    tag.U16();
                    current.Add(new SwfRemove(tag.U16()));
                    break;
                case 28:
                    current.Add(new SwfRemove(tag.U16()));
                    break;
                case 39:
                    var sprite = tag.U16();
                    tag.U16();
                    characters[sprite] = new SwfSprite(Timeline(tag, characters, bitmaps, classes));
                    break;
                case 76:
                    var exports = tag.U16();
                    for (var i = 0; i < exports; i++)
                    {
                        var exported = tag.U16();
                        classes[tag.String()] = exported;
                    }
                    break;
                case 43:
                    labels.TryAdd(tag.String(), frames.Count);
                    break;
                default:
                    break;
            }
        }
        return End(frames, current, labels);
    }

    // changes after the last ShowFrame still make a frame
    private static SwfTimeline End(List<IReadOnlyList<SwfDisplayOp>> frames, List<SwfDisplayOp> current, Dictionary<string, int> labels)
    {
        if (current.Count > 0)
        {
            frames.Add(current);
        }
        return new SwfTimeline(frames, labels);
    }

    // PlaceObject2, or with version3 PlaceObject3; clip actions, filters and blend modes after the clip depth are left unread
    private static SwfPlace Place(SwfBits tag, bool version3)
    {
        var flags = tag.U8();
        var flags3 = version3 ? tag.U8() : 0;
        var depth = tag.U16();
        if (version3 && ((flags3 & 0x08) != 0 || ((flags3 & 0x10) != 0 && (flags & 0x02) != 0)))
        {
            tag.String();
        }
        ushort? character = (flags & 0x02) != 0 ? tag.U16() : null;
        Matrix3x2? matrix = (flags & 0x04) != 0 ? Pixels(tag.Matrix()) : null;
        SwfColorTransform? color = (flags & 0x08) != 0 ? tag.ColorTransform(true) : null;
        if ((flags & 0x10) != 0)
        {
            tag.U16();
        }
        if ((flags & 0x20) != 0)
        {
            tag.String();
        }
        int? clipDepth = (flags & 0x40) != 0 ? tag.U16() : null;
        return new SwfPlace(depth, (flags & 0x01) != 0, character, matrix, color, clipDepth);
    }

    // shapes are read in pixels, so a placement's translation is too
    private static Matrix3x2 Pixels(Matrix3x2 twips) => twips with { M31 = twips.M31 / 20, M32 = twips.M32 / 20 };

    private static byte[] ReadAll(Stream stream)
    {
        using var output = new MemoryStream();
        stream.CopyTo(output);
        return output.ToArray();
    }

    private static byte[] Inflate(Stream stream)
    {
        using var zlib = new ZLibStream(stream, CompressionMode.Decompress, leaveOpen: true);
        return ReadAll(zlib);
    }
}
