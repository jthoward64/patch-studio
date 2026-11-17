// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Traits shown as checkboxes, or as radio buttons when at most one is on.</summary>
internal sealed class TraitChecksViewModel(string? name, bool radio) : TraitNodeViewModel(name)
{
    /// <summary>Updated in place, so rows kept keep their controls.</summary>
    public ObservableCollection<TraitRowViewModel> Rows { get; } = [];

    public bool Radio => radio;

    public TraitChecksViewModel Update(IReadOnlyList<TraitRowViewModel> rows)
    {
        CollectionSync.To(Rows, rows);
        return this;
    }
}
