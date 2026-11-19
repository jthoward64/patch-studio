// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;

namespace PatchStudio.ViewModels;

/// <summary>Brings a bound collection in line with a list by removing, moving and inserting, so items it keeps keep their controls.</summary>
internal static class CollectionSync
{
    /// <param name="current">The bound collection.</param>
    /// <param name="target">The items wanted, in order; items are matched by reference.</param>
    public static void To<T>(ObservableCollection<T> current, IReadOnlyList<T> target)
        where T : class
    {
        var wanted = target.ToHashSet<object>(ReferenceEqualityComparer.Instance);
        for (var i = current.Count - 1; i >= 0; i--)
        {
            if (!wanted.Contains(current[i]))
            {
                current.RemoveAt(i);
            }
        }
        for (var i = 0; i < target.Count; i++)
        {
            if (i < current.Count && ReferenceEquals(current[i], target[i]))
            {
                continue;
            }
            var at = IndexFrom(current, target[i], i);
            if (at >= 0)
            {
                current.Move(at, i);
            }
            else
            {
                current.Insert(i, target[i]);
            }
        }
    }

    private static int IndexFrom<T>(ObservableCollection<T> items, T item, int start)
        where T : class
    {
        for (var i = start; i < items.Count; i++)
        {
            if (ReferenceEquals(items[i], item))
            {
                return i;
            }
        }
        return -1;
    }

    /// <returns>The items wanted, with an equal one already shown in place of each, so it keeps its control.</returns>
    public static List<T> Kept<T>(IEnumerable<T> shown, IEnumerable<T> wanted)
        where T : class
    {
        var old = new Dictionary<T, T>();
        foreach (var item in shown)
        {
            old.TryAdd(item, item);
        }
        return [.. wanted.Select(w => old.GetValueOrDefault(w) ?? w)];
    }
}
