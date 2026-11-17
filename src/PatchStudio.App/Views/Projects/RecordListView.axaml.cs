// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data template in ProjectView.axaml")]
internal sealed partial class RecordListView : UserControl
{
    public RecordListView() => InitializeComponent();

    // DataGrid.SelectedItems cannot be bound
    private void SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is RecordListViewModel list && sender is DataGrid grid)
        {
            list.SelectedRows = [.. grid.SelectedItems.OfType<RecordRowViewModel>()];
        }
    }
}
