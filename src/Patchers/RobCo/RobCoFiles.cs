// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.RobCo;

/// <summary>A folder's files in the order RobCo reads them (object_armors.cpp:551-614).</summary>
internal static class RobCoFiles
{
    private static readonly string[] PluginExtensions = [".esp", ".esl", ".esm"];

    /// <summary>Breadth first, each directory's entries as Wine lists them; files ending in <c>.ini</c>.</summary>
    /// <param name="modlist">The data folder.</param>
    /// <param name="folder">The folder, relative to the data folder.</param>
    /// <param name="gated">Whether a file whose name holds a plugin extension needs a loaded plugin named as the whole name before <c>.ini</c>.</param>
    public static IEnumerable<string> List(IModlistContext modlist, string folder, bool gated) =>
        modlist.FilesUnder(folder)
            .Where(p => p.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) && (!gated || ForLoadedPlugin(modlist, Path.GetFileName(p)[..^4])))
            .OrderBy(p => p.Count(c => c == '/'))
            .ThenBy(p => p, WineOrder);

    // Wine compares names upper-cased, then exactly (dlls/ntdll/unix/file.c name_compare)
    private static readonly IComparer<string> WineOrder = Comparer<string>.Create((a, b) =>
        StringComparer.OrdinalIgnoreCase.Compare(a, b) is var folded and not 0 ? folded : StringComparer.Ordinal.Compare(a, b));

    // strstr on the stem is case-sensitive; the plugin lookup is not
    private static bool ForLoadedPlugin(IModlistContext modlist, string stem) =>
        !PluginExtensions.Any(e => stem.Contains(e, StringComparison.Ordinal))
        || modlist.LoadOrder.Any(p => p.FileName.String.Equals(stem, StringComparison.OrdinalIgnoreCase));
}
