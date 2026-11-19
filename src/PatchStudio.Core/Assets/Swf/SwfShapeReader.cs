// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>Reads DefineShape to DefineShape4.</summary>
internal static class SwfShapeReader
{
    private static readonly Matrix3x2 Pixels = Matrix3x2.CreateScale(1 / 20f);

    /// <param name="bits">The tag after its character ID.</param>
    /// <param name="version">1 to 4, for DefineShape to DefineShape4.</param>
    /// <param name="bitmaps">The bitmaps defined so far, by character ID.</param>
    public static SwfShape Read(SwfBits bits, int version, IReadOnlyDictionary<ushort, SwfBitmap> bitmaps)
    {
        bits.Rect();
        var nonZero = false;
        if (version == 4)
        {
            bits.Rect();
            nonZero = (bits.U8() & 0x04) != 0;
        }
        var paths = new List<SwfPath>();
        var styles = Styles(bits, version, bitmaps, nonZero);
        var (x, y, fill0, fill1, line) = (0, 0, 0, 0, 0);
        while (true)
        {
            if (bits.Flag())
            {
                var edge = Edge(bits, x, y);
                styles.Add(edge, fill0, fill1, line);
                (x, y) = edge.To;
                continue;
            }
            var flags = bits.Unsigned(5);
            if (flags == 0)
            {
                break;
            }
            if ((flags & 1) != 0)
            {
                var moveBits = (int)bits.Unsigned(5);
                (x, y) = (bits.Signed(moveBits), bits.Signed(moveBits));
            }
            // indices are read with the old set's widths, and refer to the new set when this record brings one
            fill0 = (flags & 2) != 0 ? (int)bits.Unsigned(styles.FillBits) : (flags & 16) != 0 ? 0 : fill0;
            fill1 = (flags & 4) != 0 ? (int)bits.Unsigned(styles.FillBits) : (flags & 16) != 0 ? 0 : fill1;
            line = (flags & 8) != 0 ? (int)bits.Unsigned(styles.LineBits) : (flags & 16) != 0 ? 0 : line;
            if ((flags & 16) != 0)
            {
                paths.AddRange(styles.Paths());
                styles = Styles(bits, version, bitmaps, nonZero);
            }
        }
        paths.AddRange(styles.Paths());
        return new SwfShape(paths);
    }

    private static SwfStyleSet Styles(SwfBits bits, int version, IReadOnlyDictionary<ushort, SwfBitmap> bitmaps, bool nonZero)
    {
        var fillCount = (int)bits.U8();
        if (fillCount == 0xFF && version >= 2)
        {
            fillCount = bits.U16();
        }
        var fills = Enumerable.Range(0, fillCount).Select(_ => Fill(bits, version, bitmaps)).ToList();
        var lineCount = (int)bits.U8();
        if (lineCount == 0xFF)
        {
            lineCount = bits.U16();
        }
        var lines = Enumerable.Range(0, lineCount).Select(_ => Line(bits, version, bitmaps)).ToList();
        var fillBits = (int)bits.Unsigned(4);
        return new SwfStyleSet(fills, lines, fillBits, (int)bits.Unsigned(4), nonZero);
    }

    private static SwfPaint Fill(SwfBits bits, int version, IReadOnlyDictionary<ushort, SwfBitmap> bitmaps)
    {
        var type = bits.U8();
        switch (type)
        {
            case 0x00:
                return new SolidPaint(version >= 3 ? bits.Rgba() : bits.Rgb());
            case 0x10 or 0x12 or 0x13:
                var matrix = bits.Matrix() * Pixels;
                var count = bits.U8() & 0x0F;
                var stops = Enumerable.Range(0, count).Select(_ => new SwfGradientStop(bits.U8() / 255f, version >= 3 ? bits.Rgba() : bits.Rgb())).ToList();
                if (type == 0x13)
                {
                    bits.U16();
                }
                return new GradientPaint(type != 0x10, stops, matrix);
            case >= 0x40 and <= 0x43:
                var id = bits.U16();
                var placed = bits.Matrix() * Pixels;
                return bitmaps.TryGetValue(id, out var bitmap)
                    ? new BitmapPaint(bitmap, placed, type is 0x40 or 0x42, type is 0x40 or 0x41, SwfColorTransform.Identity)
                    : new SolidPaint(default);
            default:
                throw new ProblemException(new UnreadableFile(null, FileKind.Swf, FileFault.UnknownFillStyle, type));
        }
    }

    private static (float Width, SwfPaint Paint) Line(SwfBits bits, int version, IReadOnlyDictionary<ushort, SwfBitmap> bitmaps)
    {
        var width = bits.U16() / 20f;
        if (version < 4)
        {
            return (width, new SolidPaint(version >= 3 ? bits.Rgba() : bits.Rgb()));
        }
        bits.Unsigned(2);
        var join = bits.Unsigned(2);
        var hasFill = bits.Flag();
        bits.Unsigned(11);
        if (join == 2)
        {
            bits.U16();
        }
        return (width, hasFill ? Fill(bits, version, bitmaps) : new SolidPaint(bits.Rgba()));
    }

    private static SwfEdge Edge(SwfBits bits, int x, int y)
    {
        var straight = bits.Flag();
        var size = (int)bits.Unsigned(4) + 2;
        if (!straight)
        {
            var (cx, cy) = (x + bits.Signed(size), y + bits.Signed(size));
            return new SwfEdge((x, y), (cx, cy), (cx + bits.Signed(size), cy + bits.Signed(size)));
        }
        var (dx, dy) = (0, 0);
        if (bits.Flag())
        {
            (dx, dy) = (bits.Signed(size), bits.Signed(size));
        }
        else if (bits.Flag())
        {
            dy = bits.Signed(size);
        }
        else
        {
            dx = bits.Signed(size);
        }
        return new SwfEdge((x, y), null, (x + dx, y + dy));
    }
}
