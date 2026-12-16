// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.ComponentModel;
using Avalonia.Collections;
using Avalonia.Controls;

namespace PatchStudio.Views.Projects;

/// <summary>Orders a grid's rows by a value, rows without one last whichever way the column sorts.</summary>
/// <param name="grid">The grid sorting with it.</param>
/// <param name="value">A row's value; null or empty for none.</param>
internal sealed class EmptyLastComparer(DataGrid grid, Func<object, IComparable?> value) : IComparer
{
    public int Compare(object? x, object? y)
    {
        var (a, b) = (Value(x), Value(y));
        if (a is null || b is null)
        {
            var last = a is null ? (b is null ? 0 : 1) : -1;
            // the grid negates a descending comparison, which would put these first
            return Descending ? -last : last;
        }
        return a is string text ? StringComparer.CurrentCultureIgnoreCase.Compare(text, b) : a.CompareTo(b);
    }

    private IComparable? Value(object? row) => row is null || value(row) is not { } v || v is "" ? null : v;

    // asked per comparison, so walked without allocating
    private bool Descending
    {
        get
        {
            if (grid.CollectionView?.SortDescriptions is { } sorts)
            {
                foreach (var sort in sorts)
                {
                    if (sort is DataGridComparerSortDescription mine && mine.SourceComparer == this)
                    {
                        return mine.Direction == ListSortDirection.Descending;
                    }
                }
            }
            return false;
        }
    }
}
