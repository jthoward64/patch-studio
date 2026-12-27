// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using PatchStudio.ViewModels.Workspaces;
using PatchStudio.Views.Controls;

namespace PatchStudio.Views.Projects;

/// <summary>Keeps the rows selected in a grid and those its list holds selected the same, as DataGrid.SelectedItems cannot be bound.</summary>
internal sealed class GridSelection<TRow>
    where TRow : class
{
    private readonly DataGrid _grid;
    private IRowList<TRow>? _list;
    private bool _replacing;
    // the grid's selection being written to the list
    private bool _picking;
    private bool _reselecting;
    private INotifyCollectionChanged? _view;
    // the row that last left the grid from its end
    private object? _leftEnd;
    // rows leaving the grid, which then selects one row itself, dropping others still listed
    private bool _leaving;
    // the focused row, until the grid has laid out rows and can scroll to it
    private TRow? _scrolling;
    // the focused row as the list was last followed
    private TRow? _followed;

    /// <param name="grid">The grid, its DataContext the list.</param>
    public GridSelection(DataGrid grid)
    {
        _grid = grid;
        // only a view in a window writes the pick
        grid.SelectionChanged += (_, _) =>
        {
            if (!_replacing && grid.IsAttachedToVisualTree() && grid.DataContext is IRowList<TRow> list)
            {
                Picked(list);
            }
        };
        grid.PropertyChanged += (_, e) =>
        {
            if (e.Property == DataGrid.ItemsSourceProperty)
            {
                FollowView();
            }
        };
        grid.LayoutUpdated += (_, _) =>
        {
            if (_scrolling is not null)
            {
                Dispatcher.UIThread.Post(ScrollFocused, DispatcherPriority.Background);
            }
        };
        FollowView();
    }

    private void FollowView()
    {
        _view?.CollectionChanged -= Left;
        _view = _grid.CollectionView;
        _view?.CollectionChanged += Left;
    }

    // told in the order shown, before the grid selects another row
    private void Left(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _leaving = e.Action == NotifyCollectionChangedAction.Remove;
        _leftEnd = e is { Action: NotifyCollectionChangedAction.Remove, OldItems: [.., var last] } && e.OldStartingIndex == _grid.CollectionView?.Cast<object>().Count() ? last : null;
    }

    /// <summary>Shows the list's selection from now on; none when null.</summary>
    public void Follow(IRowList<TRow>? list)
    {
        if (_list is not null)
        {
            _list.PropertyChanged -= ListChanged;
            ((INotifyCollectionChanged)_list.Rows).CollectionChanged -= Relisted;
            _followed = _list.Selected;
        }
        _list = list;
        if (_list is not null)
        {
            _list.PropertyChanged += ListChanged;
            // a selection given while its rows were not listed, as while a restored filter is still read, shows once they are
            ((INotifyCollectionChanged)_list.Rows).CollectionChanged += Relisted;
            ShowSelected(_list.Selected);
            ShowSelectedRows();
            if (!ReferenceEquals(_list.Selected, _followed))
            {
                Scroll(_list.Selected);
            }
        }
    }

    /// <summary>Selects the row that many on as the grid sorts them; with none selected, forward starts at the top and back at the bottom.
    /// The first step towards a row that took the place of one that left stays on it, so none is skipped.</summary>
    public void Step(int by)
    {
        List<object> rows = [.. _grid.CollectionView?.Cast<object>() ?? []];
        if (rows.Count == 0)
        {
            return;
        }
        if (_list is { StaysOn: not 0 } list)
        {
            var stays = list.StaysOn == by;
            list.StaysOn = 0;
            if (stays)
            {
                return;
            }
        }
        var at = _grid.SelectedItem is { } selected ? rows.IndexOf(selected) : -1;
        _grid.SelectedItem = rows[at < 0 ? (by > 0 ? 0 : rows.Count - 1) : Math.Clamp(at + by, 0, rows.Count - 1)];
        _grid.ScrollIntoView(_grid.SelectedItem, null);
    }

    /// <summary>Selects the rows listed that are not selected, and no others.</summary>
    public void Invert()
    {
        if (_grid.DataContext is not IRowList<TRow> list)
        {
            return;
        }
        var selected = list.SelectedRows.ToHashSet();
        List<TRow> rows = [.. list.Rows.Where(r => !selected.Contains(r))];
        List<TRow> shown = [.. _grid.SelectedItems.OfType<TRow>()];
        _replacing = true;
        try
        {
            GridSelectionHold.While(_grid, () => Replace([.. list.Rows], rows, shown, null));
        }
        finally
        {
            _replacing = false;
        }
        Picked(list);
    }

    private void ListChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IRowList<>.SelectedRows))
        {
            ShowSelectedRows();
        }
        if (e.PropertyName is nameof(IRowList<>.Selected) && _list is not null)
        {
            if (!_picking)
            {
                _list.StaysOn = 0;
            }
            ShowSelected(_list.Selected);
            Scroll(_list.Selected);
        }
    }

    // after the grid has laid out what it lists, as it ignores a scroll before
    private void Scroll(TRow? focused)
    {
        _scrolling = focused;
        if (focused is not null)
        {
            Dispatcher.UIThread.Post(ScrollFocused, DispatcherPriority.Background);
        }
    }

    private void ScrollFocused()
    {
        if (_scrolling is { } row && ReferenceEquals(_list?.Selected, row))
        {
            if (GridTop.Row(_grid) is null || _grid.CollectionView?.Contains(row) != true)
            {
                return;
            }
            _grid.ScrollIntoView(row, null);
        }
        _scrolling = null;
    }

    // once for a run of changes
    private void Relisted(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _leaving = false;
        if (!_reselecting)
        {
            _reselecting = true;
            Dispatcher.UIThread.Post(() =>
            {
                _reselecting = false;
                ShowSelectedRows();
            }, DispatcherPriority.Background);
        }
    }

    private void ShowSelected(TRow? selected)
    {
        if (ReferenceEquals(_grid.SelectedItem, selected))
        {
            return;
        }
        _replacing = true;
        try
        {
            _grid.SelectedItem = selected;
        }
        finally
        {
            _replacing = false;
        }
    }

    // the list's selection among the rows the grid lists, unless it came from the grid
    private void ShowSelectedRows()
    {
        if (_list is null || _picking)
        {
            return;
        }
        var listed = _list.Rows.ToHashSet();
        List<TRow> rows = [.. _list.SelectedRows.Where(listed.Contains)];
        List<TRow> shown = [.. _grid.SelectedItems.OfType<TRow>()];
        if (rows.ToHashSet().SetEquals(shown))
        {
            return;
        }
        _replacing = true;
        try
        {
            GridSelectionHold.While(_grid, () => Replace(listed, rows, shown, _list.Selected));
        }
        finally
        {
            _replacing = false;
        }
    }

    // the grid's selection held meanwhile, so it is worked out once
    private void Replace(HashSet<TRow> listed, List<TRow> rows, List<TRow> shown, TRow? focused)
    {
        // most rows go in as one range with the rest taken off, and most come off at once
        if (rows.Count > 1 && (long)(listed.Count - rows.Count) * listed.Count < (long)rows.Count * rows.Count / 2)
        {
            _grid.SelectedItem = focused is not null && rows.Contains(focused) ? focused : rows[0];
            _grid.SelectAll();
            foreach (var left in listed.Except(rows))
            {
                _grid.SelectedItems.Remove(left);
            }
            return;
        }
        if (shown.Count - rows.Count > rows.Count)
        {
            _grid.SelectedItem = null;
            shown = [];
        }
        // the grid can keep a focused row it did not list, as one focused while filtered out, which rows added to it then lose
        if (shown.Count == 0 && rows.Count > 0)
        {
            _grid.SelectedItem = null;
            _grid.SelectedItem = focused is not null && rows.Contains(focused) ? focused : rows[0];
            shown = [.. _grid.SelectedItems.OfType<TRow>()];
        }
        foreach (var gone in shown.Except(rows))
        {
            _grid.SelectedItems.Remove(gone);
        }
        foreach (var row in rows.Except(shown))
        {
            _grid.SelectedItems.Add(row);
        }
    }

    private void Picked(IRowList<TRow> list)
    {
        _picking = true;
        try
        {
            // shown in the grid again once the rows have left
            if (_leaving && list.SelectedRows.Where(r => _grid.CollectionView?.Contains(r) == true).ToList() is { Count: > 0 } left)
            {
                list.StaysOn = 0;
                list.SelectedRows = left;
                list.Selected = list.Selected is { } focused && left.Contains(focused) ? focused : left[0];
                return;
            }
            list.StaysOn = StaysOn(list);
            list.SelectedRows = [.. _grid.SelectedItems.OfType<TRow>()];
            list.Selected = _grid.SelectedItem as TRow;
        }
        finally
        {
            _picking = false;
        }
    }

    // the grid selected another row itself when the one in focus left; one selected along with it is no replacement
    private int StaysOn(IRowList<TRow> list) =>
        list.Selected is not { } gone || _grid.SelectedItem is not TRow now || list.SelectedRows.Contains(now) || _grid.CollectionView?.Contains(gone) != false ? 0
        : ReferenceEquals(gone, _leftEnd) ? -1 : 1;
}
