// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists;

/// <summary>Files a path's winner beats, kept beside the winners by path.</summary>
internal static class Shadowed
{
    public static void Add<T>(Dictionary<string, List<T>> shadowed, string path, T beaten)
    {
        if (!shadowed.TryGetValue(path, out var list))
        {
            shadowed[path] = list = [];
        }
        list.Add(beaten);
    }

    /// <returns>The beaten files then the winner, lowest priority first; none when the path has no winner.</returns>
    public static IReadOnlyList<T> All<T>(Dictionary<string, T> winners, Dictionary<string, List<T>> shadowed, string path) =>
        winners.TryGetValue(path, out var winner) ? [.. shadowed.GetValueOrDefault(path) ?? [], winner] : [];
}
