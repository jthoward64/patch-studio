// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>Where the virtual data folder appears: a path that never exists on disk, so nothing reaches the real one by mistake.</summary>
internal sealed class VirtualDataPath
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "patchstudio-" + Guid.NewGuid().ToString("N"), "Data");

    /// <returns>The path relative to the data folder, <c>""</c> for the folder itself, or null outside it.</returns>
    public string? ToData(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        return full.Equals(Root, StringComparison.OrdinalIgnoreCase) ? ""
            : full.StartsWith(Root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? DataPath.Normalize(full[(Root.Length + 1)..])
            : null;
    }

    /// <param name="dataPath">Relative to the data folder.</param>
    public string ToFull(string dataPath) => dataPath.Length == 0 ? Root : Path.Combine(Root, dataPath.Replace('/', Path.DirectorySeparatorChar));
}
