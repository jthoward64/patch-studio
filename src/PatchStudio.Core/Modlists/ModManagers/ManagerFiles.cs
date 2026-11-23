// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers;

/// <summary>Files a mod manager keeps at a mod's root for itself; they never reach the data folder.</summary>
internal static class ManagerFiles
{
    public static bool Contains(string layerPath) =>
        layerPath.Equals(MetaIni.FileName, StringComparison.OrdinalIgnoreCase)
        || layerPath.Equals("readme.txt", StringComparison.OrdinalIgnoreCase)
        || layerPath.StartsWith("fomod/", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a file is one a mod manager wrote at a mod folder's root to keep track of the mod, as it does in a mod it has just made.</summary>
    /// <param name="folder">The mod's folder.</param>
    /// <param name="path">The file.</param>
    public static bool Bookkeeping(string folder, string path) =>
        Path.GetRelativePath(folder, path) == Path.GetFileName(path) && Amethyst.AmethystScan.SkipsFile(Path.GetFileName(path));
}
