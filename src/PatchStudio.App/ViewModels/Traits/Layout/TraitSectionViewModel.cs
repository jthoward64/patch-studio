// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Nodes shown one after another, under a heading when named.</summary>
internal class TraitSectionViewModel(string? name) : TraitNodeViewModel(name)
{
    /// <summary>Whether it is open under its name; one without a name has no title to fold it by, so stays open.</summary>
    public Fold Fold { get; set; } = new(true);

    /// <summary>Updated in place, so children kept keep their controls.</summary>
    public ObservableCollection<TraitNodeViewModel> Children { get; } = [];

    public TraitSectionViewModel Update(IReadOnlyList<TraitNodeViewModel> children)
    {
        CollectionSync.To(Children, children);
        return this;
    }
}
