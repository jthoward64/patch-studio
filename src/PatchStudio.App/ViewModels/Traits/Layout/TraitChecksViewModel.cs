// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Traits shown as checkboxes, or as radio buttons when at most one is on.</summary>
internal sealed class TraitChecksViewModel(string? name, bool radio, bool nested) : TraitNodeViewModel(name)
{
    /// <summary>Updated in place, so rows kept keep their controls.</summary>
    public ObservableCollection<TraitRowViewModel> Rows { get; } = [];

    public bool Radio => radio;

    /// <summary>Whether it is a group within a named section, its name a subheader rather than a heading.</summary>
    public bool Nested => nested;

    public TraitChecksViewModel Update(IReadOnlyList<TraitRowViewModel> rows)
    {
        CollectionSync.To(Rows, rows);
        return this;
    }
}
