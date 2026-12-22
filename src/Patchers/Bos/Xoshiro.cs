// SPDX-FileCopyrightText: 2020 Ryo Suzuki
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: MIT
// Ported from https://github.com/Reputeless/Xoshiro-cpp 078bf3396c31c3fa6d6f6c785b4612fb547f7132: XoshiroCpp.hpp

using System.Numerics;

namespace PatchStudio.Patchers.Bos;

/// <summary>The xoshiro256** generator, seeded through SplitMix64.</summary>
internal sealed class Xoshiro
{
    private readonly ulong[] _state = new ulong[4];

    public Xoshiro(ulong seed)
    {
        for (var i = 0; i < _state.Length; i++)
        {
            var z = seed += 0x9e3779b97f4a7c15;
            z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9;
            z = (z ^ (z >> 27)) * 0x94d049bb133111eb;
            _state[i] = z ^ (z >> 31);
        }
    }

    public ulong Next()
    {
        var result = BitOperations.RotateLeft(_state[1] * 5, 7) * 9;
        var t = _state[1] << 17;
        _state[2] ^= _state[0];
        _state[3] ^= _state[1];
        _state[1] ^= _state[2];
        _state[0] ^= _state[3];
        _state[2] ^= t;
        _state[3] = BitOperations.RotateLeft(_state[3], 45);
        return result;
    }
}
