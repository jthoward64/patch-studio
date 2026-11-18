// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>The cell flags <c>setCellFlags</c> and <c>removeCellFlags</c> name (cell.cpp:372-426), matched ignoring case.</summary>
internal static class SkyPatcherCellFlags
{
    public static readonly FlagKeys Keys = new("setCellFlags", "removeCellFlags", new Dictionary<RecordFlagKind, string>
    {
        [RecordFlagKind.HasWater] = "haswater",
        [RecordFlagKind.CantTravelFromHere] = "cantravelfromhere",
        [RecordFlagKind.NoLodWater] = "nolodwater",
        [RecordFlagKind.PublicArea] = "publicarea",
        [RecordFlagKind.HandChanged] = "handchanged",
        [RecordFlagKind.ShowSky] = "showsky",
        [RecordFlagKind.UseSkyLighting] = "useskylighting",
    });

    /// <summary>Flags SkyPatcher changes that no plugin field holds.</summary>
    public static readonly IReadOnlySet<string> Unmodelled = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "hastempdata", "warntoleave" };
}
