// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;

namespace PatchStudio.Core.Tests.Assets.Swf;

/// <summary>Small SWF files built tag by tag.</summary>
internal static class TestSwf
{
    public static byte[] Movie(bool compressed, params byte[][] tags)
    {
        var body = new SwfBitWriter().Rect(2560, 2560).U16(24 << 8).U16(1).Bytes([.. tags.SelectMany(t => t), .. Tag(0, _ => { })]).ToArray();
        var header = new SwfBitWriter().Bytes(compressed ? "CWS"u8.ToArray() : "FWS"u8.ToArray()).U8(10).U32(8 + body.Length).ToArray();
        if (!compressed)
        {
            return [.. header, .. body];
        }
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(body);
        }
        return [.. header, .. output.ToArray()];
    }

    public static byte[] Tag(int code, Action<SwfBitWriter> write)
    {
        var body = new SwfBitWriter();
        write(body);
        var bytes = body.ToArray();
        return new SwfBitWriter().U16((code << 6) | 0x3F).U32(bytes.Length).Bytes(bytes).ToArray();
    }

    /// <summary>
    /// DefineShape3: a square of <paramref name="twips"/> from the origin, filled by what <paramref name="fill"/> writes, which lies on the left
    /// of its clockwise edges or with <paramref name="fill0"/> on their right, and stroked when <paramref name="line"/> is given.
    /// </summary>
    public static byte[] Square(int id, int twips, Action<SwfBitWriter> fill, bool fill0 = false, (int Width, byte[] Rgba)? line = null) => Tag(32, w =>
    {
        w.U16(id).Rect(twips, twips).U8(1);
        fill(w);
        if (line is { } l)
        {
            w.U8(1).U16(l.Width).Bytes(l.Rgba);
        }
        else
        {
            w.U8(0);
        }
        w.Bits(1, 4).Bits(line is null ? 0 : 1, 4);
        // a style change: move to the origin, then the fill's index and the line's
        w.Bits(0, 1).Bits((line is null ? 0 : 0b01000) | (fill0 ? 0b00010 : 0b00100) | 0b00001, 5).Bits(1, 5).Bits(0, 1).Bits(0, 1).Bits(1, 1);
        if (line is not null)
        {
            w.Bits(1, 1);
        }
        foreach (var (dx, dy) in new[] { (twips, 0), (0, twips), (-twips, 0), (0, -twips) })
        {
            w.Bits(1, 1).Bits(1, 1).Bits(14, 4).Bits(0, 1).Bits(dx == 0 ? 1 : 0, 1).Bits(dx == 0 ? dy : dx, 16);
        }
        w.Bits(0, 1).Bits(0, 5).Align();
    });

    public static Action<SwfBitWriter> Solid(byte r, byte g, byte b, byte a = 255) => w => w.U8(0x00).Bytes([r, g, b, a]);

    public static byte[] Place(int depth, int character, int translateX = 0, int translateY = 0, float? scale = null, (int R, int G, int B, int A)? color = null, int? clipDepth = null) =>
        Tag(26, w =>
        {
            w.U8(0x02 | 0x04 | (color is null ? 0 : 0x08) | (clipDepth is null ? 0 : 0x40)).U16(depth).U16(character).Matrix(translateX, translateY, scale);
            if (color is { } c)
            {
                w.ColorTransform(c.R, c.G, c.B, c.A);
            }
            if (clipDepth is { } clip)
            {
                w.U16(clip);
            }
        });

    public static byte[] Remove(int depth) => Tag(28, w => w.U16(depth));

    public static byte[] Label(string label) => Tag(43, w => w.String(label));

    public static byte[] ShowFrame() => Tag(1, _ => { });

    public static byte[] Sprite(int id, params byte[][] tags) => Tag(39, w => w.U16(id).U16(1).Bytes([.. tags.SelectMany(t => t), .. Tag(0, _ => { })]));

    public static byte[] SymbolClass(params (int Id, string Name)[] exports) => Tag(76, w =>
    {
        w.U16(exports.Length);
        foreach (var (id, name) in exports)
        {
            w.U16(id).String(name);
        }
    });
}
