// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using F = Mutagen.Bethesda.Fallout4;
using S = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>A cell's maximum heights, valued by their bytes.</summary>
internal sealed class MaxHeightField() : CopiedField("MaxHeightData")
{
    public override object? Value(IMajorRecordGetter record) => record switch
    {
        S.ICellGetter { MaxHeightData: { } heights } => MaxHeights.Of(heights.Offset, heights.HeightMap),
        F.ICellGetter { MaxHeightData: { } heights } => MaxHeights.Of(heights.Offset, heights.HeightMap),
        _ => null,
    };
}
