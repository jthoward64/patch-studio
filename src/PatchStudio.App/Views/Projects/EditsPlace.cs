// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Controls;

namespace PatchStudio.Views.Projects;

/// <summary>Keeps an Edits grid's selection the same as its list's, and the grid where it was scrolled to as its rows are read again.</summary>
internal sealed class EditsPlace
{
    private readonly DataGrid _grid;
    private EditsViewModel? _list;
    // the grid's selection being written to the list
    private bool _picking;
    // the list's selection being written to the grid
    private bool _selecting;
    // rows given to the grid and not selected in it yet, when what it selects is its own doing
    private bool _placing;
    // the Edits from the top row down before the rows changed; empty when the grid was at its top
    private List<EditKey> _from = [];

    public EditsPlace(DataGrid grid)
    {
        _grid = grid;
        grid.SelectionChanged += (_, _) =>
        {
            if (!_selecting && !_placing && _list is not null)
            {
                _picking = true;
                _list.SelectedRows = [.. grid.SelectedItems.OfType<EditRowViewModel>()];
                _picking = false;
            }
        };
        // what the user does before the rows are placed is done to them placed
        grid.AddHandler(InputElement.PointerPressedEvent, (_, _) => Place(), RoutingStrategies.Tunnel);
        grid.AddHandler(InputElement.KeyDownEvent, (_, _) => Place(), RoutingStrategies.Tunnel);
    }

    /// <summary>Shows the list's selection from now on; none when null.</summary>
    public void Follow(EditsViewModel? list)
    {
        if (ReferenceEquals(_list, list))
        {
            return;
        }
        if (_list is not null)
        {
            _list.PropertyChanging -= Changing;
            _list.PropertyChanged -= Changed;
        }
        (_list, _from) = (list, []);
        if (_list is not null)
        {
            _list.PropertyChanging += Changing;
            _list.PropertyChanged += Changed;
            PlaceSoon();
        }
    }

    private void Changing(object? sender, PropertyChangingEventArgs e)
    {
        if (e.PropertyName is nameof(EditsViewModel.Rows) && !_placing)
        {
            List<EditRowViewModel> rows = [.. _grid.CollectionView?.OfType<EditRowViewModel>() ?? []];
            var top = GridTop.Row(_grid) is EditRowViewModel row ? rows.IndexOf(row) : 0;
            _from = top > 0 ? [.. rows.Skip(top).Select(r => r.Key)] : [];
        }
    }

    private void Changed(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(EditsViewModel.Rows))
        {
            PlaceSoon();
        }
        else if (e.PropertyName is nameof(EditsViewModel.SelectedRows) && !_picking && !_placing)
        {
            Select();
        }
    }

    // once the grid has sorted and laid out the rows
    private void PlaceSoon()
    {
        if (!_placing)
        {
            _placing = true;
            Dispatcher.UIThread.Post(() =>
            {
                Place();
                Scroll();
            }, DispatcherPriority.Background);
        }
    }

    private void Place()
    {
        if (_placing)
        {
            Select();
            _placing = false;
        }
    }

    private void Select()
    {
        var wanted = _list?.SelectedRows.ToHashSet<object>(ReferenceEqualityComparer.Instance) ?? [];
        var shown = _grid.SelectedItems.OfType<object>().ToHashSet(ReferenceEqualityComparer.Instance);
        _selecting = true;
        GridSelectionHold.While(_grid, () =>
        {
            foreach (var row in shown.Where(r => !wanted.Contains(r)))
            {
                _grid.SelectedItems.Remove(row);
            }
            foreach (var row in wanted.Where(r => !shown.Contains(r)))
            {
                _grid.SelectedItems.Add(row);
            }
        });
        _selecting = false;
    }

    private void Scroll()
    {
        if (_from.Count > 0 && _list is not null)
        {
            var rows = _list.Rows.DistinctBy(r => r.Key).ToDictionary(r => r.Key);
            if (_from.Find(rows.ContainsKey) is { } top)
            {
                GridTop.To(_grid, rows[top]);
            }
            _from = [];
        }
    }
}
