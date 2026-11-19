// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Noggog;

namespace PatchStudio.Core.Records.Access;

/// <summary>A whole percent the game holds as a byte, as Mutagen holds it.</summary>
internal static class BytePercent
{
    /// <summary>The percent Mutagen writes as the byte, which it truncates from the percent times 100.</summary>
    public static Percent Of(double whole) => new(Math.Min(1, (whole + 1e-6) / 100));
}
