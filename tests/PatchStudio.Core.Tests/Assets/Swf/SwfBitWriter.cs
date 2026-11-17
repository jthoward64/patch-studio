// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Tests.Assets.Swf;

/// <summary>Writes SWF's bit-packed and little-endian values, most significant bit first.</summary>
internal sealed class SwfBitWriter
{
    private readonly List<byte> _bytes = [];
    private int _bit;

    public SwfBitWriter Bits(long value, int count)
    {
        for (var i = count - 1; i >= 0; i--)
        {
            if (_bit == 0)
            {
                _bytes.Add(0);
            }
            if (((value >> i) & 1) != 0)
            {
                _bytes[^1] |= (byte)(1 << (7 - _bit));
            }
            _bit = (_bit + 1) % 8;
        }
        return this;
    }

    public SwfBitWriter Align()
    {
        _bit = 0;
        return this;
    }

    public SwfBitWriter U8(int value) => Align().Bits(value, 8);

    public SwfBitWriter U16(int value) => U8(value & 0xFF).U8(value >> 8);

    public SwfBitWriter U32(long value) => U16((int)(value & 0xFFFF)).U16((int)(value >> 16));

    public SwfBitWriter Bytes(byte[] bytes)
    {
        Align();
        _bytes.AddRange(bytes);
        return this;
    }

    public SwfBitWriter String(string text) => Bytes([.. System.Text.Encoding.UTF8.GetBytes(text), 0]);

    public SwfBitWriter Rect(int xMax, int yMax) => Align().Bits(16, 5).Bits(0, 16).Bits(xMax, 16).Bits(0, 16).Bits(yMax, 16).Align();

    /// <summary>A MATRIX with a scale when given, translating in twips.</summary>
    public SwfBitWriter Matrix(int translateX, int translateY, float? scale = null)
    {
        Align();
        if (scale is { } s)
        {
            var fixedScale = (int)(s * 65536);
            Bits(1, 1).Bits(24, 5).Bits(fixedScale, 24).Bits(fixedScale, 24);
        }
        else
        {
            Bits(0, 1);
        }
        return Bits(0, 1).Bits(20, 5).Bits(translateX, 20).Bits(translateY, 20).Align();
    }

    /// <summary>A CXFORMWITHALPHA with multipliers only.</summary>
    public SwfBitWriter ColorTransform(int red, int green, int blue, int alpha) =>
        Align().Bits(0, 1).Bits(1, 1).Bits(10, 4).Bits(red, 10).Bits(green, 10).Bits(blue, 10).Bits(alpha, 10).Align();

    public byte[] ToArray() => [.. _bytes];
}
