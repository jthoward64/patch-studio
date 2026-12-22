// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>The configs a CLibUtil framework finds in the data folder (CLibUtil distribution.hpp:29-47, get_configs).</summary>
public static class RootConfigs
{
    /// <summary>Loose <c>.ini</c> files directly in the folder whose name holds the tag, the extension compared exactly, in byte order.</summary>
    /// <param name="modlist">The modlist's files.</param>
    /// <param name="tag">The text the name must hold, such as <c>_KID</c>.</param>
    /// <param name="folder">The folder read instead of the data folder, relative to it and ending in a slash; empty for the data folder.</param>
    public static IEnumerable<string> List(IModlistContext modlist, string tag, string folder = "") =>
        modlist.FilesUnder(folder, nested: false)
            .Where(p => Named(p[folder.Length..], tag) && modlist.IsLoose(p))
            .Order(StringComparer.Ordinal);

    /// <summary>Whether a config of the tag can have the file name.</summary>
    public static bool Named(string name, string tag) => name.Contains(tag, StringComparison.Ordinal) && name.EndsWith(".ini", StringComparison.Ordinal);

    /// <summary>Configs of the tag go directly in the data folder, placed by name.</summary>
    public static RuleFilePlaces Places(string tag) => new([], [], name => Named(name, tag) ? name : null);
}
