// SPDX-FileCopyrightText: 2005-2014 Daniel James
// SPDX-FileCopyrightText: 2021-2025 Peter Dimov
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: BSL-1.0
// Ported from https://github.com/boostorg/container_hash 2698b43803c012601e6bb1a6116e83767b97986c: include/boost/container_hash/hash.hpp
// Ported from https://github.com/boostorg/container_hash 2698b43803c012601e6bb1a6116e83767b97986c: include/boost/container_hash/detail/hash_mix.hpp
// Ported from https://github.com/boostorg/container_hash 2698b43803c012601e6bb1a6116e83767b97986c: include/boost/container_hash/detail/hash_range.hpp
// Ported from https://github.com/boostorg/container_hash 2698b43803c012601e6bb1a6116e83767b97986c: include/boost/container_hash/detail/mulx.hpp

using System.Buffers.Binary;

namespace PatchStudio.Patchers.Bos;

/// <summary><c>boost::hash_combine</c> as a 64-bit build hashes numbers and text.</summary>
internal static class BoostHash
{
    private const ulong Golden = 0x9e3779b97f4a7c15;
    private const ulong Square = 0xdf442d22ce4859b9;

    public static ulong Combine(ulong seed, ulong value) => Mix(seed + 0x9e3779b9 + value);

    public static ulong Combine(ulong seed, ReadOnlySpan<byte> text) => Combine(seed, Range(text));

    private static ulong Mix(ulong x)
    {
        const ulong M = 0xe9846af9b1a615d;
        x ^= x >> 32;
        x *= M;
        x ^= x >> 32;
        x *= M;
        return x ^ (x >> 28);
    }

    private static ulong Range(ReadOnlySpan<byte> text)
    {
        var w = Fold(Golden, Square);
        var h = w ^ (ulong)text.Length;
        for (; text.Length >= 8; text = text[8..])
        {
            w += Golden;
            h ^= Fold(BinaryPrimitives.ReadUInt64LittleEndian(text) + w, Square);
        }
        var n = text.Length;
        ulong last = 0;
        if (n >= 4)
        {
            last = ((ulong)BinaryPrimitives.ReadUInt32LittleEndian(text[(n - 4)..]) << ((n - 4) * 8)) | BinaryPrimitives.ReadUInt32LittleEndian(text);
        }
        else if (n >= 1)
        {
            var (x1, x2) = ((n - 1) & 2, n >> 1);
            last = ((ulong)text[x1] << (x1 * 8)) | ((ulong)text[x2] << (x2 * 8)) | text[0];
        }
        w += Golden;
        h ^= Fold(last + w, Square);
        return Fold(h + w, Square);
    }

    private static ulong Fold(ulong x, ulong y) => Math.BigMul(x, y, out var low) ^ low;
}
