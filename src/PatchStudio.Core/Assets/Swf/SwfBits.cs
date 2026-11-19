// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using System.Text;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>Reads SWF's bit-packed and little-endian values from one tag's bytes.</summary>
internal sealed class SwfBits(ReadOnlyMemory<byte> data)
{
    private int _bit;

    public int Position { get; private set; }

    public bool AtEnd => Position >= data.Length;

    /// <summary>The bytes from the current one to the end.</summary>
    public ReadOnlyMemory<byte> Rest
    {
        get
        {
            Align();
            return data[Math.Min(Position, data.Length)..];
        }
    }

    public uint Unsigned(int bits)
    {
        uint value = 0;
        for (var i = 0; i < bits; i++)
        {
            value = (value << 1) | (uint)((Current() >> (7 - _bit)) & 1);
            if (++_bit == 8)
            {
                (_bit, Position) = (0, Position + 1);
            }
        }
        return value;
    }

    public int Signed(int bits) => bits == 0 ? 0 : (int)(Unsigned(bits) << (32 - bits)) >> (32 - bits);

    /// <summary>A 16.16 fixed-point value.</summary>
    public float Fixed(int bits) => Signed(bits) / 65536f;

    public bool Flag() => Unsigned(1) == 1;

    public void Align()
    {
        if (_bit != 0)
        {
            (_bit, Position) = (0, Position + 1);
        }
    }

    public byte U8()
    {
        Align();
        var value = Current();
        Position++;
        return value;
    }

    public ushort U16() => (ushort)(U8() | (U8() << 8));

    public uint U32() => U16() | ((uint)U16() << 16);

    /// <summary>The next <paramref name="length"/> bytes as a tag of their own.</summary>
    public SwfBits Tag(int length)
    {
        Align();
        if (Position + length > data.Length)
        {
            throw new ProblemException(new UnreadableFile(null, FileKind.Swf, FileFault.TagPastEnd));
        }
        var tag = new SwfBits(data.Slice(Position, length));
        Position += length;
        return tag;
    }

    public void Skip(int bytes)
    {
        Align();
        Position += bytes;
    }

    /// <summary>A null-terminated string, UTF-8 as SWF 6 and later write it.</summary>
    public string String()
    {
        Align();
        var span = data.Span[Math.Min(Position, data.Length)..];
        var end = span.IndexOf((byte)0);
        if (end < 0)
        {
            throw new ProblemException(new UnreadableFile(null, FileKind.Swf, FileFault.UnterminatedString));
        }
        Position += end + 1;
        return Encoding.UTF8.GetString(span[..end]);
    }

    /// <summary>A RECT, in twips.</summary>
    public (int XMin, int XMax, int YMin, int YMax) Rect()
    {
        Align();
        var bits = (int)Unsigned(5);
        var rect = (Signed(bits), Signed(bits), Signed(bits), Signed(bits));
        Align();
        return rect;
    }

    /// <summary>A MATRIX, translating in twips.</summary>
    public Matrix3x2 Matrix()
    {
        Align();
        var (scaleX, scaleY, skew0, skew1) = (1f, 1f, 0f, 0f);
        if (Flag())
        {
            var bits = (int)Unsigned(5);
            (scaleX, scaleY) = (Fixed(bits), Fixed(bits));
        }
        if (Flag())
        {
            var bits = (int)Unsigned(5);
            (skew0, skew1) = (Fixed(bits), Fixed(bits));
        }
        var translateBits = (int)Unsigned(5);
        var (x, y) = (Signed(translateBits), Signed(translateBits));
        Align();
        return new Matrix3x2(scaleX, skew0, skew1, scaleY, x, y);
    }

    /// <summary>A CXFORM, or with <paramref name="alpha"/> a CXFORMWITHALPHA.</summary>
    public SwfColorTransform ColorTransform(bool alpha)
    {
        Align();
        var (hasAdd, hasMultiply) = (Flag(), Flag());
        var bits = (int)Unsigned(4);
        var (rm, gm, bm, am) = hasMultiply ? (Signed(bits), Signed(bits), Signed(bits), alpha ? Signed(bits) : 256) : (256, 256, 256, 256);
        var (ra, ga, ba, aa) = hasAdd ? (Signed(bits), Signed(bits), Signed(bits), alpha ? Signed(bits) : 0) : (0, 0, 0, 0);
        Align();
        return new SwfColorTransform(rm, gm, bm, am, ra, ga, ba, aa);
    }

    public SwfColor Rgb() => new(U8(), U8(), U8(), 255);

    public SwfColor Rgba() => new(U8(), U8(), U8(), U8());

    private byte Current() => Position < data.Length ? data.Span[Position] : throw new ProblemException(new UnreadableFile(null, FileKind.Swf, FileFault.EndsInsideTag));
}
