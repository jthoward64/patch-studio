// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

internal sealed partial class ReferencesView : UserControl
{
    public ReferencesView() => InitializeComponent();

    private ReferencesViewModel? List => DataContext as ReferencesViewModel;

    // the grid's selected items cannot be bound
    private void SelectionChanged(object? sender, SelectionChangedEventArgs e) =>
        List?.SelectedRows = [.. Rows.SelectedItems.OfType<ReferenceRowViewModel>()];

    // a handled press skips the grid's selecting the row; the menu opens on release regardless
    private void CellPressed(object? sender, DataGridCellPointerPressedEventArgs e)
    {
        if (e.PointerPressedEventArgs.GetCurrentPoint(this).Properties.IsRightButtonPressed)
        {
            e.PointerPressedEventArgs.Handled = true;
        }
    }

    // the menu acts on the row it opens on, or the selection that row is in; off the rows it does not open
    private void MenuRequested(object? sender, ContextRequestedEventArgs e)
    {
        var row = (e.Source as Visual)?.FindAncestorOfType<DataGridRow>(includeSelf: true)?.DataContext as ReferenceRowViewModel;
        if (row is null)
        {
            e.Handled = true;
        }
        List?.MenuRow = row;
    }

    private void RowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control { DataContext: ReferenceRowViewModel row } && List is { } list)
        {
            list.MenuRow = null;
            if (!list.SelectedRows.Contains(row))
            {
                list.SelectedRows = [row];
            }
            list.Open.Run();
        }
    }
}
