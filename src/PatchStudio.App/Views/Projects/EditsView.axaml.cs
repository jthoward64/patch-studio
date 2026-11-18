// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

internal sealed partial class EditsView : UserControl
{
    public EditsView() => InitializeComponent();

    private EditsViewModel? List => DataContext as EditsViewModel;

    // the grid's selected items cannot be bound
    private void SelectionChanged(object? sender, SelectionChangedEventArgs e) =>
        List?.SelectedRows = [.. Rows.SelectedItems.OfType<EditRowViewModel>()];

    private void RowsKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && List is { } list)
        {
            list.Remove.Execute().Subscribe();
            e.Handled = true;
        }
    }
}
