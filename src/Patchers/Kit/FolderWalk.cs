// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A folder's files as a framework walking it with <c>readdir</c> meets them, under Wine or Proton.</summary>
public static class FolderWalk
{
    // Wine compares names upper-cased, then exactly (dlls/ntdll/unix/file.c name_compare)
    private static readonly IComparer<string> WineOrder = Comparer<string>.Create((a, b) =>
        StringComparer.OrdinalIgnoreCase.Compare(a, b) is var folded and not 0 ? folded : StringComparer.Ordinal.Compare(a, b));

    /// <summary>Breadth first: a directory's files before its subdirectories', each directory's entries in Wine's listing order.</summary>
    /// <param name="modlist">The data folder.</param>
    /// <param name="folder">The folder, relative to the data folder.</param>
    public static IEnumerable<string> BreadthFirst(IModlistContext modlist, string folder) =>
        modlist.FilesUnder(folder).OrderBy(p => p.Count(c => c == '/')).ThenBy(p => p, WineOrder);
}
