// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace PatchStudio.Views.Controls;

/// <summary>Reads and sets which row a grid is scrolled to.</summary>
internal static class GridTop
{
    /// <summary>The first row at least half in sight; null with none laid out.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="rows">Its rows' panel, when known, to look through no more than it.</param>
    public static object? Row(DataGrid grid, Visual? rows = null) =>
        (rows?.GetVisualChildren() ?? grid.GetVisualDescendants()).OfType<DataGridRow>()
            .Where(r => r.IsVisible && r.Bounds.Bottom > r.Bounds.Height / 2)
            .OrderBy(r => r.Bounds.Top)
            .Select(r => r.DataContext)
            .FirstOrDefault(r => r is not null);

    /// <summary>Scrolls a row to the top; the grid ignores it until it has laid out rows.</summary>
    public static void To(DataGrid grid, object row)
    {
        // a row scrolled to from below lands at the top
        if (grid.CollectionView?.Cast<object>().LastOrDefault() is { } last)
        {
            grid.ScrollIntoView(last, null);
        }
        grid.ScrollIntoView(row, null);
    }
}
