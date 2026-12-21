// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Noggog;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>A cell's maximum heights as one value.</summary>
/// <param name="Offset">The height the map's steps start from.</param>
/// <param name="Heights">The map's bytes, row by row.</param>
internal sealed record MaxHeights(float Offset, string Heights)
{
    public static MaxHeights Of(float offset, IReadOnlyArray2d<byte> map) => new(offset, Convert.ToBase64String([.. map.Select(p => p.Value)]));
}
