// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>An INI as SimpleIni reads it for KID (4.26) and FLM (4.19), multikey and without multi-line values: the unnamed section's keys, every one kept, ordered by key name.</summary>
public static class SimpleIni
{
    /// <param name="modlist">The data folder.</param>
    /// <param name="path">The file.</param>
    /// <returns>Each entry with its line, in the order the framework meets them: by key name in any case, file order among equal keys.</returns>
    public static IEnumerable<(RuleSource Source, string Key, string Value)> Read(IModlistContext modlist, string path) =>
        IniFile.Read(modlist, path, keyOnly: false)
            .Where(s => s.Name.Length == 0)
            .SelectMany(s => s.Entries)
            .Select(e => (e.Source, e.Key, e.Value!))
            .OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase);
}
