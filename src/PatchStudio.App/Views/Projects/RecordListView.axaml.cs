// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects.Panels;
using Path = Avalonia.Controls.Shapes.Path;

namespace PatchStudio.Views.Projects;

internal sealed partial class RecordListView : UserControl
{
    private const double FilterFlyoutWidth = 360;

    // the order columns give way in as the list narrows, last to go first
    private static readonly string[] Priority = ["Name", "Flag", "Slots", "Type", "EditorId", "Plugin", "FormId", "Origin"];

    private readonly RecordsPanel _panel;
    private readonly AvaloniaList<MenuItem> _columnItems = [];
    private readonly Flyout _filtersFlyout = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
    private double _filterLine;
    // the type the filter line was measured for
    private RecordKind? _filterLineKind;
    private bool _replacingSelection;
    private RecordRowViewModel? _menuRow;
    private RecordListViewModel? _list;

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
        FiltersButton.Flyout = _filtersFlyout;
        FilterDropdowns.SizeChanged += (_, _) => FitFilters();
        FilterButtons.SizeChanged += (_, _) => FitFilters();
        SizeChanged += (_, e) =>
        {
            if (e.WidthChanged)
            {
                FitFilters();
            }
        };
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
        rowMenu.Opening += (_, _) =>
        {
            _menuRow = rowMenu.Target?.DataContext as RecordRowViewModel;
            newLocation.IsVisible = _list?.ShowsCells ?? false;
        };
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
        };
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow();
        FillSlotMenu();
    }

    // the list is followed only while the view is in a window, and caught up with when it comes back to one
    private void Follow()
    {
        _list?.PropertyChanged -= ListChanged;
        _list = DataContext as RecordListViewModel;
        if (this.IsAttachedToVisualTree())
        {
            _list?.PropertyChanged += ListChanged;
        }
        ShowColumns();
        LabelFilters();
        RefitFilters();
    }

    private void FillSlotMenu()
    {
        var menu = (MenuFlyout)SlotButton.Flyout!;
        menu.Items.Clear();
        if (_list is not { } list)
        {
            return;
        }
        var any = new MenuItem { Header = Strings.RecordsAnySlot };
        any.Click += (_, _) => list.ClearSlots();
        menu.Items.Add(any);
        menu.Items.Add(new Separator());
        foreach (var group in list.SlotGroups)
        {
            menu.Items.Add(CycleItem(group.Label, group, nameof(SlotGroupChoice.Mark), group.Cycle));
        }
        if (list.SlotGroups.Count > 0)
        {
            menu.Items.Add(new Separator());
        }
        foreach (var choice in list.SlotChoices)
        {
            menu.Items.Add(CycleItem(choice.Label, choice, nameof(SlotChoice.Mark), choice.Cycle));
        }
    }

    // an item that stays open while clicked through its states, its mark as the icon
    private static MenuItem CycleItem(string label, object choice, string mark, Action cycle)
    {
        var item = new MenuItem
        {
            Header = label,
            StaysOpenOnClick = true,
            Icon = new TextBlock { DataContext = choice, [!TextBlock.TextProperty] = new Binding(mark) },
        };
        item.Click += (_, _) => cycle();
        return item;
    }

    private void ListChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(RecordListViewModel.ShowsSlots) or nameof(RecordListViewModel.ShowsTypes))
        {
            ShowColumns();
        }
        if (e.PropertyName is nameof(RecordListViewModel.Kind))
        {
            RefitFilters();
        }
        if (e.PropertyName is nameof(RecordListViewModel.ActiveFilters))
        {
            LabelFilters();
        }
    }

    // one set of filter controls: in the toolbar while each of its two lines fits, else in the Filters button's flyout
    private void FitFilters()
    {
        if (!FiltersButton.IsVisible)
        {
            WrapPanel[] lines = [FilterDropdowns, FilterButtons];
            if (!lines.Any(Wraps))
            {
                return;
            }
            _filterLine = lines.Max(LineWidth);
            _filterLineKind = _list?.Kind;
            Collapse(true);
        }
        else if (Bounds.Width >= _filterLine)
        {
            Collapse(false);
        }
    }

    // another type shows other filters, so their line is measured again inline
    private void RefitFilters()
    {
        if (FiltersButton.IsVisible && _list?.Kind != _filterLineKind)
        {
            Collapse(false);
        }
    }

    private static bool Wraps(WrapPanel line) =>
        line.Children.Where(c => c.IsVisible).ToList() is { Count: > 0 } shown && line.Bounds.Height > shown.Max(c => c.Bounds.Height) + 1;

    private static double LineWidth(WrapPanel line)
    {
        var shown = line.Children.Where(c => c.IsVisible).ToList();
        return shown.Sum(c => c.Bounds.Width) + (line.ItemSpacing * Math.Max(shown.Count - 1, 0));
    }

    private void Collapse(bool collapse)
    {
        if (collapse)
        {
            InlineFilters.Content = null;
            FilterPanel.MaxWidth = FilterFlyoutWidth;
            _filtersFlyout.Content = FilterPanel;
        }
        else
        {
            _filtersFlyout.Hide();
            _filtersFlyout.Content = null;
            FilterPanel.MaxWidth = double.PositiveInfinity;
            InlineFilters.Content = FilterPanel;
        }
        FiltersButton.IsVisible = collapse;
    }

    private void LabelFilters() =>
        FiltersButton.Content = _list is { ActiveFilters: > 0 and var count } ? Formats.Format(Formats.RecordsFiltersActive, count) : Strings.RecordsFilters;

    private void NarrowToSameMeshes(object? sender, RoutedEventArgs e) => _list?.SameMeshesOnly = true;

    private void ClearSameMeshes(object? sender, RoutedEventArgs e) => _list?.SameMeshesOnly = false;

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

    private void RowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control { DataContext: RecordRowViewModel row })
        {
            Keep(row);
        }
    }

    private void KeepTraits(object? sender, RoutedEventArgs e) => Keep(_menuRow);

    private void NewLocation(object? sender, RoutedEventArgs e) => _list?.NewLocation.Run(_menuRow);

    private void ApplySuggestions(object? sender, RoutedEventArgs e) => _list?.ApplySuggestions.Run(_menuRow);

    private void Keep(RecordRowViewModel? row) => _list?.KeepTraits.Run(row);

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
        list.SelectedRows = [.. rows];
    }

    // DataGrid.SelectedItems cannot be bound
    private void SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_replacingSelection && DataContext is RecordListViewModel list && sender is DataGrid grid)
        {
            list.SelectedRows = [.. grid.SelectedItems.OfType<RecordRowViewModel>()];
        }
    }
}
