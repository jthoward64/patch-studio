// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace PatchStudio.Views.Projects;

/// <summary>Where a grid's row menu opens and which rows it acts on.</summary>
internal static class GridRowMenu
{
    /// <returns>The row a pointer asked for the menu on; null when the keyboard asked, so the menu acts on the selection.</returns>
    /// <remarks>A pointer asking off the rows opens no menu.</remarks>
    public static T? RowOf<T>(ContextRequestedEventArgs e)
        where T : class
    {
        if (!e.TryGetPosition(null, out _))
        {
            return null;
        }
        var row = (e.Source as Visual)?.FindAncestorOfType<DataGridRow>(includeSelf: true)?.DataContext as T;
        e.Handled = row is null;
        return row;
    }

    /// <summary>Runs the action on Enter, which the grid would otherwise take to move down a row.</summary>
    public static void OnEnter(DataGrid grid, Action act) => grid.AddHandler(InputElement.KeyDownEvent, (_, e) =>
    {
        if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None)
        {
            act();
            e.Handled = true;
        }
    }, RoutingStrategies.Tunnel);
}
