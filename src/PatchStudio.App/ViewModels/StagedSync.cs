// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using Avalonia.Threading;

namespace PatchStudio.ViewModels;

/// <summary>
/// Brings a bound collection in line with a list as <see cref="CollectionSync"/> does, but in steps: the items it already holds and the first
/// at once, then each other new item in a UI thread job of its own at background priority, so the window draws between them.
/// </summary>
/// <param name="current">The bound collection.</param>
internal sealed class StagedSync<T>(ObservableCollection<T> current)
    where T : class
{
    private int _generation;

    /// <param name="target">The items wanted, in order; a later call drops the steps still to come.</param>
    public void To(IReadOnlyList<T> target)
    {
        var generation = ++_generation;
        var shown = target.Where((item, i) => i == 0 || current.Contains(item)).ToHashSet(ReferenceEqualityComparer.Instance);
        Step(target, shown, generation);
    }

    private void Step(IReadOnlyList<T> target, HashSet<object?> shown, int generation)
    {
        CollectionSync.To(current, [.. target.Where(shown.Contains)]);
        if (target.FirstOrDefault(item => !shown.Contains(item)) is { } next)
        {
            Dispatcher.UIThread.Post(
                () =>
                {
                    if (generation == _generation)
                    {
                        shown.Add(next);
                        Step(target, shown, generation);
                    }
                },
                DispatcherPriority.Background);
        }
    }
}
