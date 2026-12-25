// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A folder's loose files as a framework walking it with <c>readdir</c> meets them, under Wine or Proton.</summary>
public static class FolderWalk
{
    /// <summary>The order Wine lists a directory's entries in: upper-cased, then exactly (dlls/ntdll/unix/file.c name_compare).</summary>
    public static IComparer<string> Order { get; } = Comparer<string>.Create((a, b) =>
        StringComparer.OrdinalIgnoreCase.Compare(a, b) is var folded and not 0 ? folded : StringComparer.Ordinal.Compare(a, b));

    /// <summary>Breadth first: a directory's files before its subdirectories', each directory's entries in Wine's listing order.</summary>
    /// <param name="modlist">The data folder.</param>
    /// <param name="folder">The folder, relative to the data folder.</param>
    public static IEnumerable<string> BreadthFirst(IModlistContext modlist, string folder) =>
        modlist.FilesUnder(folder).Where(modlist.IsLoose).Select(p => (Path: p, Names: p.Split('/')))
            .OrderBy(p => p.Names.Length).ThenBy(p => p.Names, Folded).ThenBy(p => p.Path, StringComparer.Ordinal).Select(p => p.Path);

    // name by name, so a folder comes before one whose name goes on from its own
    private static readonly IComparer<string[]> Folded = Comparer<string[]>.Create((a, b) => a.Zip(b, StringComparer.OrdinalIgnoreCase.Compare).FirstOrDefault(c => c != 0));
}
