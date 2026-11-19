// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

internal sealed partial class EditsView : UserControl
{
    // a value is edited in place only from a double-click, never from a click on a selected cell
    private bool _editing;
    private IDisposable? _asking;

    public EditsView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Answer();
        AttachedToVisualTree += (_, _) => Answer();
        DetachedFromVisualTree += (_, _) => _asking?.Dispose();
    }

    // the list's questions are answered only while the view is in a window to show them over
    private void Answer()
    {
        _asking?.Dispose();
        _asking = this.IsAttachedToVisualTree()
            ? List?.AskValue.RegisterHandler(async context =>
                context.SetOutput(TopLevel.GetTopLevel(this) is Window owner && await new EditValueWindow(context.Input).ShowDialog<bool>(owner).ConfigureAwait(true)))
            : null;
    }

    private EditsViewModel? List => DataContext as EditsViewModel;

    // the grid's selected items cannot be bound
    private void SelectionChanged(object? sender, SelectionChangedEventArgs e) =>
        List?.SelectedRows = [.. Rows.SelectedItems.OfType<EditRowViewModel>()];

    private void RowsKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && List is { } list)
        {
            list.Remove.Run();
            e.Handled = true;
        }
    }

    private void RowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is not Control { DataContext: EditRowViewModel row } || List is not { } list)
        {
            return;
        }
        if (row.Trait is not null)
        {
            list.ShowTraitOf(row);
        }
        else if (row.IsFlipped)
        {
            _ = list.FlipAsync(row);
        }
        else if (row.IsTyped)
        {
            _editing = true;
            Rows.CurrentColumn = Rows.Columns.OfType<DataGridTemplateColumn>().Single();
            Rows.BeginEdit();
            _editing = false;
        }
        else if (row.IsManual)
        {
            _ = list.EditRowAsync(row);
        }
    }

    private void RowBeginningEdit(object? sender, DataGridBeginningEditEventArgs e) => e.Cancel = !_editing;

    private void RowCellEditEnding(object? sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction == DataGridEditAction.Commit && e.EditingElement is TextBox box && e.Row.DataContext is EditRowViewModel row && List is { } list)
        {
            _ = list.TypeAsync(row, box.Text ?? "");
        }
    }
}
