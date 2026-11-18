// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>The config files FLM reads, in its order (Manipulator.hpp:346-366, CLibUtil distribution.hpp:30-44).</summary>
internal static class FlmFiles
{
    private const string Folder = "FLM";

    /// <summary>Loose <c>.ini</c> files directly in the data folder whose name holds <c>_FLM</c>, in byte order; then every loose
    /// <c>.ini</c> directly in <c>FLM</c>, in the folder's listing order. Both compare the extension exactly.</summary>
    public static IEnumerable<string> List(IModlistContext modlist)
    {
        var root = modlist.FilesUnder("")
            .Where(p => !p.Contains('/', StringComparison.Ordinal) && p.Contains("_FLM", StringComparison.Ordinal) && Ini(p) && modlist.IsLoose(p))
            .Order(StringComparer.Ordinal);
        var folder = FolderWalk.BreadthFirst(modlist, Folder)
            .Where(p => p.Count(c => c == '/') == 1 && Ini(p) && modlist.IsLoose(p));
        return root.Concat(folder);
    }

    private static bool Ini(string path) => path.EndsWith(".ini", StringComparison.Ordinal);
}
