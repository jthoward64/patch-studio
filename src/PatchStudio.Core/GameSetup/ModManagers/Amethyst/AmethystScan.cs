// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst;

/// <summary>What Amethyst's mod scan skips (<c>filegraph/adapter.py</c> <c>_scan_root</c>, default <c>filemap_exclude_dirs</c>).</summary>
internal static class AmethystScan
{
    // filegraph/paths.py EXCLUDE_NAMES
    private static readonly HashSet<string> ExcludedNames =
    [
        with(StringComparer.OrdinalIgnoreCase),
        "meta.ini", ".mm_overwrite_log.txt", ".mm_merge_inventory.xml", "vortex_override_instructions.json", ".amethyst_vortex_sources.json",
    ];

    public static bool SkipsFolder(string name) =>
        name.Equals("fomod", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("prefix_", StringComparison.Ordinal)
        || name == ".mm_bundle"
        || IsMacJunk(name);

    public static bool SkipsFile(string name) => ExcludedNames.Contains(name) || IsMacJunk(name);

    private static bool IsMacJunk(string name) => name.StartsWith("._", StringComparison.Ordinal) || name is ".DS_Store" or "__MACOSX";
}
