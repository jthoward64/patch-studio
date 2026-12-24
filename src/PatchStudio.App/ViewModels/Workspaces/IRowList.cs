// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.ComponentModel;

namespace PatchStudio.ViewModels.Workspaces;

/// <summary>Rows listed in a grid, several of which can be selected.</summary>
internal interface IRowList<TRow> : INotifyPropertyChanged
    where TRow : class
{
    /// <summary>The rows listed, in the order read.</summary>
    ReadOnlyObservableCollection<TRow> Rows { get; }

    /// <summary>Every selected row.</summary>
    IReadOnlyList<TRow> SelectedRows { get; set; }

    /// <summary>The selected row in focus.</summary>
    TRow? Selected { get; set; }

    /// <summary>The step, 1 forward or -1 back, that stays on the row in focus, as that row took the place of one that left the list and nothing
    /// was done to it yet; 0 for none. Set by the view.</summary>
    int StaysOn { get; set; }
}
