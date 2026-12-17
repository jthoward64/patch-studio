// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A patcher's Traits in one category.</summary>
/// <param name="title">The patcher and category.</param>
/// <param name="tip">Spells out the short group names in the title; null when it has none.</param>
internal sealed class TraitGroupViewModel(string title, string? tip)
{
    public string Title => title;

    public string? Tip => tip;

    /// <summary>Its Traits that are shown; updated in place.</summary>
    public ObservableCollection<TraitRowViewModel> Rows { get; } = [];

    /// <summary>Those of its Traits shown that take a value; updated in place.</summary>
    public ObservableCollection<Layout.TraitFieldViewModel> Fields { get; } = [];
}
