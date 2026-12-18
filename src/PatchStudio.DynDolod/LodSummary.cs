// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>DynDOLOD's own page of its messages, copied out of its folder before the next run removes it.</summary>
internal static class LodSummary
{
    private const string Kept = "summary";

    /// <param name="app">DynDOLOD's folder, as it ran.</param>
    /// <param name="layer">The layer's own folder; what an earlier run kept there goes.</param>
    /// <returns>The page's index in the copy; null when the run wrote none.</returns>
    public static string? Keep(string app, string layer)
    {
        var into = Path.Combine(layer, Kept);
        if (Directory.Exists(into))
        {
            Directory.Delete(into, recursive: true);
        }
        var from = Path.Combine(app, LodFolders.Summary);
        if (!File.Exists(Path.Combine(from, LodFolders.SummaryIndex)))
        {
            return null;
        }
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var copy = Path.Combine(into, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
        return Path.Combine(into, LodFolders.SummaryIndex);
    }
}
