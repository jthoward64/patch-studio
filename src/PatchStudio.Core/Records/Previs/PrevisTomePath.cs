// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Previs;

/// <summary>Where the game looks for a cell's tome, its previs file.</summary>
internal static class PrevisTomePath
{
    /// <param name="cell">The cell, whose plugin the folder is named for.</param>
    /// <param name="centre">The cell its cluster's tome is named for; the cell itself for an interior.</param>
    /// <returns>Relative to the data folder.</returns>
    public static string Of(FormKey cell, FormKey centre) => $"vis/{cell.ModKey.FileName.String}/{centre.ID:x8}.uvd";
}
