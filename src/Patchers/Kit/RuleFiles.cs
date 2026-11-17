// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>The rule files of one folder as line-based patchers read them.</summary>
public static class RuleFiles
{
    private static readonly string[] PluginExtensions = [".esp", ".esm", ".esl"];

    /// <summary>Every <c>.ini</c> under the folder, breadth first; a file named for a plugin only while that plugin is loaded.</summary>
    /// <param name="modlist">The data folder.</param>
    /// <param name="folder">The folder, relative to the data folder.</param>
    /// <param name="extensionComparison">How the patcher compares a plugin extension in a file name.</param>
    public static IEnumerable<string> List(IModlistContext modlist, string folder, StringComparison extensionComparison) =>
        modlist.FilesUnder(folder)
            .Where(p => p.Contains(".ini", StringComparison.OrdinalIgnoreCase) && ForLoadedPlugin(modlist, BaseName(p), extensionComparison))
            .OrderBy(p => p.Count(c => c == '/'))
            .ThenBy(p => p, StringComparer.OrdinalIgnoreCase);

    // the name before ".ini"
    private static string BaseName(string path)
    {
        var name = Path.GetFileName(path);
        return name[..name.IndexOf(".ini", StringComparison.OrdinalIgnoreCase)];
    }

    private static bool ForLoadedPlugin(IModlistContext modlist, string name, StringComparison comparison)
    {
        var at = PluginExtensions.Select(e => name.IndexOf(e, comparison)).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
        return at < 0 || (ModKey.TryFromNameAndExtension(name[..(at + 4)]) is { } plugin && modlist.IsActive(plugin));
    }
}
