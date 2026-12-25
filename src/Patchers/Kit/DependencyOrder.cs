// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// The order po3's frameworks distribute in when what they distribute depends on other things (DependencyResolver.h): fewest direct
/// dependencies first, then first appearance, each after what it depends on.
/// </summary>
public static class DependencyOrder
{
    /// <param name="items">In the order they first appear.</param>
    /// <param name="dependencies">Each item with something it depends on, in the order the framework adds them; one that is not among <paramref name="items"/>
    /// still counts. One on itself, back round to itself or on what it already comes after is dropped.</param>
    public static IReadOnlyList<T> Of<T>(IReadOnlyList<T> items, IEnumerable<(T Item, T On)> dependencies)
        where T : notnull
    {
        var direct = items.ToDictionary(i => i, _ => new HashSet<T>());
        foreach (var (item, on) in dependencies)
        {
            if (!item.Equals(on) && !Reaches(direct, on, item) && !Reaches(direct, item, on))
            {
                direct[item].Add(on);
            }
        }
        var sorted = items.Index().OrderBy(i => direct[i.Item].Count).ThenBy(i => i.Index).Select(i => i.Item).ToList();
        var rank = sorted.Index().ToDictionary(i => i.Item, i => i.Index);
        var done = new HashSet<T>();
        var order = new List<T>();
        void Visit(T item)
        {
            if (!done.Add(item))
            {
                return;
            }
            foreach (var on in direct[item].Where(rank.ContainsKey).OrderBy(d => rank[d]))
            {
                Visit(on);
            }
            order.Add(item);
        }
        foreach (var item in sorted)
        {
            Visit(item);
        }
        return order;
    }

    private static bool Reaches<T>(Dictionary<T, HashSet<T>> direct, T from, T to)
        where T : notnull
    {
        var seen = new HashSet<T>();
        var open = new Stack<T>();
        open.Push(from);
        while (open.TryPop(out var item))
        {
            if (!direct.TryGetValue(item, out var next))
            {
                continue;
            }
            if (next.Contains(to))
            {
                return true;
            }
            foreach (var on in next.Where(seen.Add))
            {
                open.Push(on);
            }
        }
        return false;
    }
}
