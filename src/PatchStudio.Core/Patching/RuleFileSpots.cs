// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The files in a data folder that sit where a framework reads rule files.</summary>
internal static class RuleFileSpots
{
    /// <summary>Whether the file sits under one of the places' roots, or where its name alone places it.</summary>
    /// <param name="places">Where the framework reads rule files.</param>
    /// <param name="path">Relative to the data folder.</param>
    public static bool Holds(RuleFilePlaces places, string path)
    {
        var normalized = DataPath.Normalize(path);
        var name = normalized[(normalized.LastIndexOf('/', StringComparison.Ordinal) + 1)..];
        return places.Roots.Any(r => normalized.StartsWith(DataPath.Normalize(r) + "/", StringComparison.OrdinalIgnoreCase))
            || (places.ByName?.Invoke(name) is { } placed && string.Equals(DataPath.Normalize(placed), normalized, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The files the modlist has where the framework reads rule files, by data path.</summary>
    /// <param name="modlist">The modlist as the framework reads it.</param>
    /// <param name="places">Where the framework reads rule files.</param>
    public static IEnumerable<string> Installed(IModlistContext modlist, RuleFilePlaces places) =>
        places.Roots.SelectMany(r => modlist.FilesUnder(r)).Concat(modlist.FilesUnder("", nested: false).Where(p => Holds(places, p)))
            .Select(DataPath.Normalize).Distinct(StringComparer.OrdinalIgnoreCase);
}
