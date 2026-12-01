// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using Avalonia.Collections;
using System.Reactive.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects.Panels;
using Path = Avalonia.Controls.Shapes.Path;

namespace PatchStudio.Views.Projects;

internal sealed partial class RecordListView : UserControl
{
    // the order columns give way in as the list narrows, last to go first
    private static readonly string[] Priority = ["Name", "Flag", "Slots", "Type", "EditorId", "Plugin", "FormId", "Origin"];

    private readonly RecordsPanel _panel;
    private readonly AvaloniaList<MenuItem> _columnItems = [];
    private bool _replacingSelection;
    private RecordRowViewModel? _menuRow;
    private RecordListViewModel? _list;
    private IDisposable? _stepping;

    public RecordListView()
        : this(new RecordsPanel())
    {
    }

    /// <param name="panel">Holds which columns are hidden.</param>
    public RecordListView(RecordsPanel panel)
    {
        InitializeComponent();
        _panel = panel;
        foreach (var column in Records.Columns)
        {
            column.CustomSortComparer = new EmptyLastComparer(Records, row => SortValue((RecordRowViewModel)row, Id(column)));
        }
        ShowColumns();
        Records.SizeChanged += (_, e) =>
        {
            if (e.WidthChanged)
            {
                ShowColumns();
            }
        };
        var menu = (MenuFlyout)Resources["ColumnMenu"]!;
        // a presenter made over a still empty Items keeps its placeholder source and never sees what is added later
        menu.ItemsSource = _columnItems;
        menu.Opening += (_, _) => FillColumnMenu();
        var rowMenu = (MenuFlyout)Resources["RowMenu"]!;
        var newLocation = rowMenu.Items.OfType<MenuItem>().Single(i => i.Name == "NewLocationMenu");
        rowMenu.Opening += (_, _) => newLocation.IsVisible = _list?.ShowsCells ?? false;
        GridRowMenu.OnEnter(Records, () => Keep(null));
        FillFlagMenu(rowMenu.Items.OfType<MenuItem>().Single(i => i.Name == "FlagMenu"));
        AttachedToVisualTree += (_, _) =>
        {
            _panel.PropertyChanged += PanelChanged;
            Follow();
        };
        DetachedFromVisualTree += (_, _) =>
        {
            _panel.PropertyChanged -= PanelChanged;
            _list?.PropertyChanged -= ListChanged;
            _stepping?.Dispose();
        };
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow();
    }

    // the list is followed only while the view is in a window, and caught up with when it comes back to one
    private void Follow()
    {
        _list?.PropertyChanged -= ListChanged;
        _stepping?.Dispose();
        _list = DataContext as RecordListViewModel;
        if (this.IsAttachedToVisualTree() && _list is not null)
        {
            _list.PropertyChanged += ListChanged;
            _stepping = Observable.Merge(_list.SelectNext, _list.SelectPrevious, _list.DoneAndNext, _list.DoneAndPrevious).Subscribe(Step);
            ShowSelected(_list.Selected);
        }
        ShowColumns();
    }

    // through the rows as the grid's view sorts them; with nothing selected, forward starts at the top and back at the bottom
    private void Step(int by)
    {
        List<object> rows = [.. Records.CollectionView?.Cast<object>() ?? []];
        if (rows.Count == 0)
        {
            return;
        }
        var at = Records.SelectedItem is { } selected ? rows.IndexOf(selected) : -1;
        Records.SelectedItem = rows[at < 0 ? (by > 0 ? 0 : rows.Count - 1) : Math.Clamp(at + by, 0, rows.Count - 1)];
        Records.ScrollIntoView(Records.SelectedItem, null);
    }

    private void ListChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(RecordListViewModel.ShowsSlots) or nameof(RecordListViewModel.ShowsTypes))
        {
            ShowColumns();
        }
        if (e.PropertyName is nameof(RecordListViewModel.Selected) && _list is not null)
        {
            ShowSelected(_list.Selected);
            if (_list.Selected is { } selected)
            {
                Records.ScrollIntoView(selected, null);
            }
        }
    }

    private void ShowSelected(RecordRowViewModel? selected)
    {
        if (ReferenceEquals(Records.SelectedItem, selected))
        {
            return;
        }
        _replacingSelection = true;
        try
        {
            Records.SelectedItem = selected;
        }
        finally
        {
            _replacingSelection = false;
        }
    }

    private void NarrowToSameMeshes(object? sender, RoutedEventArgs e) => _list?.NarrowToSameMeshes();

    private void FiltersOpened(object? sender, EventArgs e) => _list?.FiltersOpen = true;

    private void FiltersClosed(object? sender, EventArgs e) => _list?.FiltersOpen = false;

    private void SavedFiltersOpened(object? sender, EventArgs e) => _list?.SavedFiltersOpen = true;

    private void SavedFiltersClosed(object? sender, EventArgs e) => _list?.SavedFiltersOpen = false;

    private void SearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _ = _list?.SubmitSearch();
            e.Handled = true;
        }
    }

    private void PanelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RecordsPanel.HiddenColumns))
        {
            ShowColumns();
        }
    }

    private void ShowColumns()
    {
        var fitting = ColumnFit.Fitting(
            Records.Columns.Where(Wanted).OrderBy(c => Array.IndexOf(Priority, Id(c))).Select(c => (Id(c), c.Width.IsAbsolute ? c.Width.Value : c.MinWidth)),
            Records.Bounds.Width);
        foreach (var column in Records.Columns)
        {
            column.IsVisible = fitting.Contains(Id(column));
        }
    }

    // shown when there is room
    private bool Wanted(DataGridColumn column) => Applies(column) && !_panel.HiddenColumns.Contains(Id(column));

    // whether the column has anything to show for the type listed
    private bool Applies(DataGridColumn column) => Id(column) switch
    {
        "Slots" => _list?.ShowsSlots ?? false,
        "Type" => _list?.ShowsTypes ?? false,
        _ => true,
    };

    // the last wanted column stays, so the headers holding this menu never all go
    private void FillColumnMenu()
    {
        var wanted = Records.Columns.Count(Wanted);
        _columnItems.Clear();
        foreach (var column in Records.Columns.Where(Applies))
        {
            var id = Id(column);
            var item = new MenuItem
            {
                Header = column.Header,
                ToggleType = MenuItemToggleType.CheckBox,
                IsChecked = Wanted(column),
                IsEnabled = !Wanted(column) || wanted > 1,
            };
            if (Wanted(column) && !column.IsVisible)
            {
                ToolTip.SetTip(item, Strings.RecordsColumnNoRoom);
            }
            item.Click += (_, _) =>
            {
                HashSet<string> hidden = Wanted(column) ? [.. _panel.HiddenColumns, id] : [.. _panel.HiddenColumns.Where(h => h != id)];
                _panel.HiddenColumns = hidden;
            };
            _columnItems.Add(item);
        }
    }

    private static string Id(DataGridColumn column) => (string)column.Tag;

    private static IComparable? SortValue(RecordRowViewModel row, string column) => column switch
    {
        "Flag" => row.Flag == FlagKind.None ? null : row.Flag,
        "Name" => row.Name,
        "EditorId" => row.EditorId,
        "FormId" => row.FormId,
        "Plugin" => row.Plugin,
        "Origin" => row.Origin,
        "Type" => row.Type,
        "Slots" => row.Slots,
        _ => throw new System.Diagnostics.UnreachableException(column),
    };

    // a handled press skips the grid's selecting the row; the menu opens on release regardless
    private void CellPressed(object? sender, DataGridCellPointerPressedEventArgs e)
    {
        var pressed = e.PointerPressedEventArgs.GetCurrentPoint(this).Properties;
        if (pressed.IsRightButtonPressed)
        {
            e.PointerPressedEventArgs.Handled = true;
        }
        else if (pressed.IsMiddleButtonPressed)
        {
            e.PointerPressedEventArgs.Handled = true;
            Keep(e.Row.DataContext as RecordRowViewModel);
        }
    }

    private void RowMenuRequested(object? sender, ContextRequestedEventArgs e) => _menuRow = GridRowMenu.RowOf<RecordRowViewModel>(e);

    private void RowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control { DataContext: RecordRowViewModel row })
        {
            Keep(row);
        }
    }

    private void KeepTraits(object? sender, RoutedEventArgs e) => Keep(_menuRow);

    private void NewLocation(object? sender, RoutedEventArgs e) => _list?.NewLocation.Run(_menuRow);

    private void AcceptSuggestions(object? sender, RoutedEventArgs e) => _list?.AcceptSuggestions.Run(_menuRow);

    private void RunRecipes(object? sender, RoutedEventArgs e) => _list?.RunRecipes.Run(_menuRow);

    private void Keep(RecordRowViewModel? row) => _list?.KeepTraits.Run(row);

    private void ClearEdits(object? sender, RoutedEventArgs e) => _list?.ClearEdits.Run(_menuRow);

    private void FillFlagMenu(MenuItem menu)
    {
        foreach (var flag in Enum.GetValues<FlagKind>().Where(f => f != FlagKind.None))
        {
            menu.Items.Add(FlagItem(flag));
        }
        menu.Items.Add(new Separator());
        menu.Items.Add(FlagItem(FlagKind.None));
    }

    private MenuItem FlagItem(FlagKind flag)
    {
        var item = new MenuItem
        {
            Header = FlagNames.Of(flag),
            Icon = new Viewbox
            {
                Width = 14,
                Height = 14,
                Child = new Path { Classes = { "glyph" }, Data = FlagIcons.GlyphOf(flag), Fill = FlagIcons.BrushOf(flag) },
            },
        };
        item.Click += (_, _) =>
        {
            if (DataContext is RecordListViewModel list)
            {
                list.Flag(flag, list.ActedOn(_menuRow));
            }
        };
        return item;
    }

    private void CopyName(object? sender, RoutedEventArgs e) => Copy(r => r.Name);

    private void CopyEditorId(object? sender, RoutedEventArgs e) => Copy(r => r.EditorId);

    private void CopyFormKey(object? sender, RoutedEventArgs e) => Copy(r => r.FormKey);

    private async void Copy(Func<RecordRowViewModel, string?> field)
    {
        if (DataContext is RecordListViewModel list && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(list.Lines(list.ActedOn(_menuRow), field)).ConfigureAwait(true);
        }
    }

    private void InvertSelection(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not RecordListViewModel list)
        {
            return;
        }
        var rows = list.Unselected();
        _replacingSelection = true;
        try
        {
            Records.SelectedItems.Clear();
            foreach (var row in rows)
            {
                Records.SelectedItems.Add(row);
            }
        }
        finally
        {
            _replacingSelection = false;
        }
        Picked(list);
    }

    // DataGrid.SelectedItems cannot be bound; only a view in a window writes the pick
    private void SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_replacingSelection && this.IsAttachedToVisualTree() && DataContext is RecordListViewModel list)
        {
            Picked(list);
        }
    }

    private void Picked(RecordListViewModel list)
    {
        list.SelectedRows = [.. Records.SelectedItems.OfType<RecordRowViewModel>()];
        list.Selected = Records.SelectedItem as RecordRowViewModel;
    }
}
