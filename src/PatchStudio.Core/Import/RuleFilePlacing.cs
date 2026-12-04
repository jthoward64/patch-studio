// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Import;

/// <summary>Where in the data folder a rule file picked from disk goes for a framework to read it.</summary>
public static class RuleFilePlacing
{
    private static readonly char[] Separators = ['/', '\\'];

    /// <returns>The file's path from the last of the framework's roots its path holds, else where its name puts it; null when neither places it.</returns>
    /// <param name="file">The file on disk.</param>
    /// <param name="places">Where the framework reads files.</param>
    public static string? Place(string file, RuleFilePlaces places)
    {
        var parts = file.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        var from = places.Roots
            .Select(r => r.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            .Where(r => r.Length > 0)
            .SelectMany(r => Enumerable.Range(0, Math.Max(0, parts.Length - r.Length)).Where(i => r.Select((s, j) => string.Equals(s, parts[i + j], StringComparison.OrdinalIgnoreCase)).All(m => m)))
            .DefaultIfEmpty(-1)
            .Max();
        return from >= 0 ? string.Join('/', parts[from..]) : places.ByName?.Invoke(parts[^1]);
    }
}
