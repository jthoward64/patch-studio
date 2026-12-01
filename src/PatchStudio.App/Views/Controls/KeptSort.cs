// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Threading;

namespace PatchStudio.Views.Controls;

/// <summary>Keeps a grid's sort when its rows are replaced, as a list read again after each change is.</summary>
internal static class KeptSort
{
    public static readonly AttachedProperty<bool> IsKeptProperty = AvaloniaProperty.RegisterAttached<DataGrid, bool>("IsKept", typeof(KeptSort));

    static KeptSort() => IsKeptProperty.Changed.AddClassHandler<DataGrid>((grid, e) =>
    {
        if (e.NewValue is true)
        {
            Keep(grid);
        }
    });

    public static bool GetIsKept(DataGrid grid) => grid.GetValue(IsKeptProperty);

    public static void SetIsKept(DataGrid grid, bool value) => grid.SetValue(IsKeptProperty, value);

    private static void Keep(DataGrid grid)
    {
        List<DataGridSortDescription> kept = [];
        AvaloniaList<DataGridSortDescription>? sorts = null;
        void Changed(object? sender, NotifyCollectionChangedEventArgs e) => kept = [.. sorts];
        // the grid makes the new rows' view as they are set, so the sort goes back on once it has
        void Follow()
        {
            sorts = grid.CollectionView?.SortDescriptions;
            if (sorts is null)
            {
                return;
            }
            if (sorts.Count == 0)
            {
                sorts.AddRange(kept);
            }
            sorts.CollectionChanged += Changed;
        }
        grid.GetObservable(DataGrid.ItemsSourceProperty).Subscribe(_ =>
        {
            // let go of the old rows' sort first, which the grid may clear as it lets them go
            sorts?.CollectionChanged -= Changed;
            sorts = null;
            Dispatcher.UIThread.Post(Follow);
        });
    }
}
