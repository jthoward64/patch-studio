// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>A folder's files in the order RobCo reads them (object_armors.cpp:551-614).</summary>
internal static class RobCoFiles
{
    private static readonly string[] PluginExtensions = [".esp", ".esl", ".esm"];

    /// <summary>Files ending in <c>.ini</c>, in <see cref="FolderWalk.BreadthFirst"/> order.</summary>
    /// <param name="modlist">The data folder.</param>
    /// <param name="folder">The folder, relative to the data folder.</param>
    /// <param name="gated">Whether a file whose name holds a plugin extension needs a loaded plugin named as the whole name before <c>.ini</c>.</param>
    public static IEnumerable<string> List(IModlistContext modlist, string folder, bool gated) =>
        FolderWalk.BreadthFirst(modlist, folder)
            .Where(p => p.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) && (!gated || ForLoadedPlugin(modlist, Path.GetFileName(p)[..^4])));

    // strstr on the stem is case-sensitive; the plugin lookup is not
    private static bool ForLoadedPlugin(IModlistContext modlist, string stem) =>
        !PluginExtensions.Any(e => stem.Contains(e, StringComparison.Ordinal))
        || modlist.LoadOrder.Any(p => p.FileName.String.Equals(stem, StringComparison.OrdinalIgnoreCase));
}
