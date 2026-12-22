// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Previs;

/// <summary>Where the game looks for a cell's precombined mesh.</summary>
internal static class PrevisMeshPath
{
    private static readonly ModKey Game = ModKey.FromFileName("Fallout4.esm");

    /// <returns>Relative to the data folder, which the game reads in any case: in a folder named for the cell's plugin, except for the base game's cells.</returns>
    public static string Of(FormKey cell, uint mesh) =>
        $"meshes/precombined/{(cell.ModKey == Game ? "" : cell.ModKey.FileName.String + "/")}{cell.ID:x8}_{mesh:x8}_oc.nif";
}
