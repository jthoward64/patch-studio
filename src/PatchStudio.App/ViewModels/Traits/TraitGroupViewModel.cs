// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A patcher's Traits in one category.</summary>
/// <param name="title">The patcher and category.</param>
internal sealed class TraitGroupViewModel(string title)
{
    public string Title => title;

    /// <summary>Its Traits that are shown; updated in place.</summary>
    public ObservableCollection<TraitRowViewModel> Rows { get; } = [];
}
