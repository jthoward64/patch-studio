// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Bos;

/// <summary>What one use of a line draws, from a generator seeded as BOS seeds it.</summary>
/// <param name="seed">The seed.</param>
/// <param name="fresh">Whether every draw starts over from the seed, so all draw alike, rather than carrying on from the one before.</param>
internal sealed class BosDice(ulong seed, bool fresh)
{
    private Xoshiro _generator = new(seed);

    /// <summary>A number from min up to max, as MSVC's <c>uniform_real_distribution&lt;float&gt;</c> draws it from Visual Studio 17.14; 17.7 rounds the
    /// last bit up instead of down.</summary>
    public float Real(float min, float max) => ((Generator().Next() >> 40) * (1f / (1 << 24)) * (max - min)) + min;

    /// <summary>A whole number from 0 to max, as MSVC's <c>uniform_int_distribution</c> draws it from Visual Studio 17.5 (Lemire's multiply).</summary>
    public ulong Whole(ulong max)
    {
        var count = max + 1;
        var generator = Generator();
        var value = Math.BigMul(generator.Next(), count, out var rest);
        if (rest < count)
        {
            var threshold = (0 - count) % count;
            while (rest < threshold)
            {
                value = Math.BigMul(generator.Next(), count, out rest);
            }
        }
        return value;
    }

    private Xoshiro Generator() => fresh ? _generator = new(seed) : _generator;
}
