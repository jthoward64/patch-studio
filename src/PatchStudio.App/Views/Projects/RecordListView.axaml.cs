// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Collections;
using System.Reactive.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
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
    private static readonly string[] Priority = ["Name", "Flag", "EditorId", "Slots", "Type", "Plugin", "FormId", "Origin"];

    private readonly RecordsPanel _panel;
    private readonly AvaloniaList<MenuItem> _columnItems = [];
    private IDisposable? _scrolling;
    private IDisposable? _scrolled;
    // the grid's realized rows, from its template
    private DataGridRowsPresenter? _rows;
    // whether a KeepTop is posted and not yet run, so a burst of scroll ticks runs it once
    private bool _keepingTop;
    private INotifyCollectionChanged? _sorts;
    private RecordRowViewModel? _menuRow;
    private RecordListViewModel? _list;
    private IDisposable? _stepping;
    private readonly GridSelection<RecordRowViewModel> _selection;

    public RecordListView()
        : this(new RecordsPanel())
    {
    }

    /// <param name="panel">Holds which columns are hidden.</param>
    public RecordListView(RecordsPanel panel)
    {
        InitializeComponent();
        _panel = panel;
        _selection = new(Records);
        foreach (var column in Records.Columns)
        {
            column.CustomSortComparer = new EmptyLastComparer(Records, row => SortValue((RecordRowViewModel)row, Id(column)));
        }
        // before the box itself, which takes the arrow keys
        Search.AddHandler(KeyDownEvent, SearchKeyDown, RoutingStrategies.Tunnel);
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
        var createOutfits = rowMenu.Items.OfType<MenuItem>().Single(i => i.Name == "CreateOutfitsMenu");
        var addToLootLists = rowMenu.Items.OfType<MenuItem>().Single(i => i.Name == "AddToLootListsMenu");
        var deleteRecords = rowMenu.Items.OfType<MenuItem>().Single(i => i.Name == "DeleteRecordsMenu");
        var clearEdits = rowMenu.Items.OfType<MenuItem>().Single(i => i.Name == "ClearEditsMenu");
        var filterBy = new RowFilterMenu(rowMenu.Items.OfType<MenuItem>().Single(i => i.Name == "FilterByMenu"));
        rowMenu.Opening += (_, _) =>
        {
            if (_list is not null)
            {
                _ = filterBy.Fill(_list.Filters, _menuRow ?? _list.Selected);
            }
            (newLocation.IsVisible, deleteRecords.IsVisible) = (_list?.ShowsCells ?? false, _list?.ActsOnCreated(_menuRow) ?? false);
            createOutfits.IsVisible = _list?.ActsOnArmors(_menuRow) ?? false;
            addToLootLists.IsVisible = _list?.ActsOnItems(_menuRow) ?? false;
            var nothing = _list?.Clearing(_menuRow) is { } cleared ? ClearEditsText.Nothing(cleared) : null;
            clearEdits.IsEnabled = nothing is null;
            ToolTip.SetTip(clearEdits, nothing ?? Strings.RecordsClearEditsTip);
        };
        GridRowMenu.OnEnter(Records, () => Keep(null));
        FillFlagMenu(rowMenu.Items.OfType<MenuItem>().Single(i => i.Name == "FlagMenu"));
        // the grid makes its collection view as its rows are set
        Records.GetObservable(DataGrid.ItemsSourceProperty).Subscribe(_ => Dispatcher.UIThread.Post(FollowSorts));
        Records.TemplateApplied += (_, e) =>
        {
            _scrolled?.Dispose();
            _rows = e.NameScope.Find<DataGridRowsPresenter>("PART_RowsPresenter");
            _scrolled = e.NameScope.Find<ScrollBar>("PART_VerticalScrollbar")?.GetObservable(RangeBase.ValueProperty).Subscribe(_ => KeepTopSoon());
        };
        Records.LayoutUpdated += (_, _) =>
        {
            if (_list?.ScrollPending is { } row)
            {
                Dispatcher.UIThread.Post(() => ScrollPending(row), DispatcherPriority.Background);
            }
        };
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
            _scrolling?.Dispose();
            _selection.Follow(null);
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
        _scrolling?.Dispose();
        _selection.Follow(null);
        _list = DataContext as RecordListViewModel;
        if (this.IsAttachedToVisualTree() && _list is not null)
        {
            _list.PropertyChanged += ListChanged;
            _stepping = Observable.Merge(_list.SelectNext, _list.SelectPrevious, _list.DoneAndNext, _list.DoneAndPrevious).Subscribe(_selection.Step);
            _scrolling = _list.WhenAnyValue(l => l.ScrollPending).Subscribe(row => Dispatcher.UIThread.Post(() => ScrollPending(row), DispatcherPriority.Background));
            _selection.Follow(_list);
            ShowSort();
        }
        ShowColumns();
    }

    private void ListChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(RecordListViewModel.ShowsSlots) or nameof(RecordListViewModel.ShowsTypes) or nameof(RecordListViewModel.ShowsKinds))
        {
            ShowColumns();
        }
        if (e.PropertyName is nameof(RecordListViewModel.Sort))
        {
            ShowSort();
        }
    }

    private void FollowSorts()
    {
        _sorts?.CollectionChanged -= SortsChanged;
        _sorts = Records.CollectionView?.SortDescriptions;
        _sorts?.CollectionChanged += SortsChanged;
        ShowSort();
    }

    // read once the grid has sorted
    private void SortsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Dispatcher.UIThread.Post(() => _list?.Sort = SortShown());

    private ColumnSort? SortShown() =>
        Records.CollectionView?.SortDescriptions.OfType<DataGridComparerSortDescription>().FirstOrDefault() is { } sort
        && Records.Columns.FirstOrDefault(c => ReferenceEquals(c.CustomSortComparer, sort.SourceComparer)) is { } column
            ? new ColumnSort(Id(column), sort.Direction == ListSortDirection.Descending)
            : null;

    private void ShowSort()
    {
        if (_list is null || _list.Sort == SortShown())
        {
            return;
        }
        if (_list.Sort is { } sort && Records.Columns.FirstOrDefault(c => Id(c) == sort.Column) is { } column)
        {
            column.Sort(sort.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending);
        }
        else
        {
            foreach (var sorted in Records.Columns)
            {
                sorted.ClearSort();
            }
        }
    }

    private void KeepTopSoon()
    {
        if (!_keepingTop)
        {
            _keepingTop = true;
            Dispatcher.UIThread.Post(() =>
            {
                _keepingTop = false;
                KeepTop();
            }, DispatcherPriority.Background);
        }
    }

    private void KeepTop()
    {
        if (_list is { ScrollWaiting: false } && this.IsAttachedToVisualTree() && TopRow() is { } top)
        {
            _list.Top = top.Record.FormKey;
        }
    }

    // the first row at least half in sight
    private RecordRowViewModel? TopRow() =>
        ((IEnumerable<Visual>?)_rows?.Children ?? Records.GetVisualDescendants()).OfType<DataGridRow>()
            .Where(r => r.IsVisible && r.Bounds.Bottom > r.Bounds.Height / 2)
            .OrderBy(r => r.Bounds.Top)
            .Select(r => r.DataContext)
            .OfType<RecordRowViewModel>()
            .FirstOrDefault();

    // the grid ignores a scroll until it has laid out rows
    private void ScrollPending(RecordRowViewModel? row)
    {
        if (row is not null && _list is { } list && ReferenceEquals(list.ScrollPending, row) && TopRow() is not null)
        {
            ScrollToTop(row);
            list.Scrolled();
        }
    }

    // a row scrolled to from below lands at the top
    private void ScrollToTop(RecordRowViewModel row)
    {
        if (Records.CollectionView?.Cast<object>().LastOrDefault() is { } last)
        {
            Records.ScrollIntoView(last, null);
        }
        Records.ScrollIntoView(row, null);
    }

    private void NarrowToSameMeshes(object? sender, RoutedEventArgs e) => _list?.NarrowToSameMeshes();

    private void NarrowToSameSet(object? sender, RoutedEventArgs e) => _ = _list?.NarrowToSameSetAsync();

    private void FiltersOpened(object? sender, EventArgs e) => _list?.FiltersOpen = true;

    private void FiltersClosed(object? sender, EventArgs e) => _list?.FiltersOpen = false;

    private void SearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (_list is not { Suggestions: var suggestions } list)
        {
            return;
        }
        if (e.Key == Key.Enter && suggestions.Highlighted is { } row)
        {
            suggestions.Choose(row);
        }
        else if (e.Key == Key.Enter)
        {
            suggestions.Dismiss();
            _ = list.SubmitSearch();
        }
        else if (e.Key is Key.Down or Key.Up && suggestions.IsOpen)
        {
            suggestions.Move(e.Key == Key.Down);
        }
        else if (e.Key == Key.Escape && suggestions.IsOpen)
        {
            suggestions.Dismiss();
        }
        else
        {
            return;
        }
        e.Handled = true;
    }

    private void SearchFocused(object? sender, RoutedEventArgs e) => _list?.Suggestions.Focused = true;

    private void SearchLeft(object? sender, RoutedEventArgs e) => _list?.Suggestions.Focused = false;

    // closed by a click elsewhere, not by having nothing left to suggest
    private void SuggestionsClosed(object? sender, EventArgs e)
    {
        if (_list?.Suggestions is { IsOpen: true } suggestions)
        {
            suggestions.Dismiss();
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
        "Kind" => _list?.ShowsKinds ?? false,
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

    private void CreateOutfits(object? sender, RoutedEventArgs e) => _list?.CreateOutfits.Run(_menuRow);

    private void AddToLootLists(object? sender, RoutedEventArgs e) => _list?.AddToLootLists.Run(_menuRow);

    private void RunRecipes(object? sender, RoutedEventArgs e) => _list?.RunRecipes.Run(_menuRow);

    private void Keep(RecordRowViewModel? row) => _list?.KeepTraits.Run(row);

    private void ClearEdits(object? sender, RoutedEventArgs e) => _list?.ClearEdits.Run(_menuRow);

    private void DeleteRecords(object? sender, RoutedEventArgs e) => _list?.DeleteRecords.Run(_menuRow);

    private void ReplaceLinks(object? sender, RoutedEventArgs e) => _list?.ReplaceLinks.Run(_menuRow);

    private void ReplaceEverywhere(object? sender, RoutedEventArgs e) => _list?.ReplaceEverywhere.Run(_menuRow);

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

    private void InvertSelection(object? sender, RoutedEventArgs e) => _selection.Invert();
}
