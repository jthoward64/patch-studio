// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using Avalonia.Controls;

namespace PatchStudio.Views.Projects;

/// <summary>Holds a grid's selection change while rows are selected or taken off one by one, so it is worked out and raised once at the end.</summary>
internal static class GridSelectionHold
{
    // DataGrid works out its whole selection again whenever this private count falls to 0, which each row added or taken off does on its own
    private static readonly PropertyInfo? Count = typeof(DataGrid).GetProperty("NoSelectionChangeCount", BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>Whether this DataGrid has the count; without it a change runs unheld.</summary>
    internal static bool Available => Count?.PropertyType == typeof(int);

    internal static void While(DataGrid grid, Action change)
    {
        if (!Available)
        {
            change();
            return;
        }
        Count!.SetValue(grid, (int)Count.GetValue(grid)! + 1);
        try
        {
            change();
        }
        finally
        {
            Count.SetValue(grid, (int)Count.GetValue(grid)! - 1);
        }
    }
}
