// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Export;

/// <summary>How the parts of a project's mod compare to what a layer asks for, one part to a file.</summary>
/// <typeparam name="T">What a part is made from.</typeparam>
/// <param name="Asked">How many the layer asks for.</param>
/// <param name="Todo">Those not made yet, or that would come out otherwise now, with their recipes.</param>
/// <param name="Nothing">How many were tried and gave nothing.</param>
/// <param name="Gone">The keys of parts built for the layer that it no longer asks for.</param>
/// <param name="Edited">The files changed by something else since they were built, which are left as they are.</param>
internal sealed record PartsAsked<T>(int Asked, IReadOnlyList<(T Item, string Recipe)> Todo, int Nothing, IReadOnlyList<string> Gone, IReadOnlyList<string> Edited)
{
    /// <param name="layer">The layer's ID.</param>
    /// <param name="prefix">What the keys of its kind of part start with, before the file's path.</param>
    /// <param name="items">What it asks for.</param>
    /// <param name="path">The path that names an item's part.</param>
    /// <param name="recipe">An item's recipe, asked from any thread.</param>
    /// <param name="parts">The parts of the mod.</param>
    /// <param name="states">Their states.</param>
    public static PartsAsked<T> Of(
        string layer, string prefix, IReadOnlyList<T> items, Func<T, string> path, Func<T, string> recipe, IReadOnlyDictionary<string, BuiltPart> parts, IReadOnlyDictionary<string, BuiltState> states)
    {
        List<(T Item, string Key)> asked = [.. items.Select(i => (i, prefix + path(i)))];
        var wanted = asked.Select(i => i.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var edited = wanted.Where(k => states.TryGetValue(k, out var state) && state == BuiltState.Edited).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var todo = asked.Where(i => !edited.Contains(i.Key)).AsParallel().AsOrdered().Select(i => (i.Item, i.Key, Recipe: recipe(i.Item)))
            .Where(i => !parts.TryGetValue(i.Key, out var part) || part.Recipe != i.Recipe || part.Layer != layer || states[i.Key] != BuiltState.Whole).ToList();
        var waiting = todo.Select(t => t.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new(
            asked.Count,
            [.. todo.Select(t => (t.Item, t.Recipe))],
            wanted.Count(k => !waiting.Contains(k) && parts.TryGetValue(k, out var part) && part.Files.Count == 0),
            [.. parts.Where(p => p.Value.Layer == layer && p.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && !wanted.Contains(p.Key)).Select(p => p.Key)],
            [.. edited.Select(k => k[prefix.Length..]).Order(StringComparer.OrdinalIgnoreCase)]);
    }
}
