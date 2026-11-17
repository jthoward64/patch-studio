// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using Avalonia.Controls;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects.Panels;

namespace PatchStudio.Views.Projects;

internal sealed partial class RecordListView : UserControl
{
    private readonly RecordsPanel _panel;

    public RecordListView()
        : this(new RecordsPanel())
    {
    }

    /// <param name="panel">Holds which columns are hidden.</param>
    public RecordListView(RecordsPanel panel)
    {
        InitializeComponent();
        _panel = panel;
        ShowColumns();
        var menu = (MenuFlyout)Resources["ColumnMenu"]!;
        menu.Opening += (_, _) => FillColumnMenu(menu);
        AttachedToVisualTree += (_, _) => _panel.PropertyChanged += PanelChanged;
        DetachedFromVisualTree += (_, _) => _panel.PropertyChanged -= PanelChanged;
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
        foreach (var column in Records.Columns)
        {
            column.IsVisible = !_panel.HiddenColumns.Contains(Id(column));
        }
    }

    // the last visible column stays, so the headers holding this menu never all go
    private void FillColumnMenu(MenuFlyout menu)
    {
        var visible = Records.Columns.Count(c => c.IsVisible);
        menu.Items.Clear();
        foreach (var column in Records.Columns)
        {
            var id = Id(column);
            var item = new MenuItem
            {
                Header = column.Header,
                ToggleType = MenuItemToggleType.CheckBox,
                IsChecked = column.IsVisible,
                IsEnabled = !column.IsVisible || visible > 1,
            };
            item.Click += (_, _) =>
            {
                HashSet<string> hidden = column.IsVisible ? [.. _panel.HiddenColumns, id] : [.. _panel.HiddenColumns.Where(h => h != id)];
                _panel.HiddenColumns = hidden;
            };
            menu.Items.Add(item);
        }
    }

    private static string Id(DataGridColumn column) => (string)column.Tag;

    // DataGrid.SelectedItems cannot be bound
    private void SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is RecordListViewModel list && sender is DataGrid grid)
        {
            list.SelectedRows = [.. grid.SelectedItems.OfType<RecordRowViewModel>()];
        }
    }
}
