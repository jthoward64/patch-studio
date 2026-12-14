// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Tests.Patching;

// the same sequence every run
internal sealed class Lcg(uint seed)
{
    public int Next(int below)
    {
        seed = (seed * 1664525) + 1013904223;
        return (int)((seed >> 8) % (uint)below);
    }
}
