// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>A folder's files in the order SkyPatcher reads them (armor.cpp:397-425).</summary>
internal static class SkyPatcherFiles
{
    private static readonly string[] PluginExtensions = [".esp", ".esl", ".esm"];

    /// <summary>Files whose name holds <c>.ini</c>, case-sensitive, in <see cref="FolderWalk.BreadthFirst"/> order; one named for a plugin only while a plugin of that whole name is loaded.</summary>
    public static IEnumerable<string> List(IModlistContext modlist, string folder) =>
        FolderWalk.BreadthFirst(modlist, folder).Where(p => Path.GetFileName(p) is var name && name.Contains(".ini", StringComparison.Ordinal) && ForLoadedPlugin(modlist, name[..name.IndexOf(".ini", StringComparison.Ordinal)]));

    private static bool ForLoadedPlugin(IModlistContext modlist, string stem) =>
        !PluginExtensions.Any(e => stem.Contains(e, StringComparison.OrdinalIgnoreCase))
        || modlist.LoadOrder.Any(p => p.FileName.String.Equals(stem, StringComparison.OrdinalIgnoreCase));
}
