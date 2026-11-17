// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers;

/// <summary>Files a mod manager keeps at a mod's root for itself; they never reach the data folder.</summary>
internal static class ManagerFiles
{
    public static bool Contains(string layerPath) =>
        layerPath.Equals(MetaIni.FileName, StringComparison.OrdinalIgnoreCase)
        || layerPath.Equals("readme.txt", StringComparison.OrdinalIgnoreCase)
        || layerPath.StartsWith("fomod/", StringComparison.OrdinalIgnoreCase);
}
