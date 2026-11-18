// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

internal sealed partial class ReferencesView : UserControl
{
    public ReferencesView() => InitializeComponent();

    private ReferencesViewModel? List => DataContext as ReferencesViewModel;

    // the grid's selected items cannot be bound
    private void SelectionChanged(object? sender, SelectionChangedEventArgs e) =>
        List?.SelectedRows = [.. Rows.SelectedItems.OfType<ReferenceRowViewModel>()];

    private void RowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control { DataContext: ReferenceRowViewModel row } && List is { } list)
        {
            if (!list.SelectedRows.Contains(row))
            {
                list.SelectedRows = [row];
            }
            list.Open.Execute().Subscribe();
        }
    }
}
