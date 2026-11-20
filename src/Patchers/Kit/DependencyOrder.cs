// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// The order po3's frameworks distribute in when what they distribute depends on other things they distribute (DependencyResolver.h): fewest
/// dependencies first, then first appearance, each after what it depends on.
/// </summary>
public static class DependencyOrder
{
    /// <param name="items">In the order they first appear.</param>
    /// <param name="dependencies">What each depends on, among <paramref name="items"/>.</param>
    public static IReadOnlyList<T> Of<T>(IReadOnlyList<T> items, Func<T, IReadOnlySet<T>> dependencies)
        where T : notnull
    {
        var sorted = items.Index().OrderBy(i => dependencies(i.Item).Count).ThenBy(i => i.Index).Select(i => i.Item).ToList();
        var rank = sorted.Index().ToDictionary(i => i.Item, i => i.Index);
        var done = new HashSet<T>();
        var visiting = new HashSet<T>();
        var order = new List<T>();
        // depth first, dependencies first; an edge back into the path is a cycle and dropped
        void Visit(T item)
        {
            if (done.Contains(item) || !visiting.Add(item))
            {
                return;
            }
            foreach (var dependency in dependencies(item).OrderBy(d => rank[d]))
            {
                Visit(dependency);
            }
            visiting.Remove(item);
            done.Add(item);
            order.Add(item);
        }
        foreach (var item in sorted)
        {
            Visit(item);
        }
        return order;
    }
}
