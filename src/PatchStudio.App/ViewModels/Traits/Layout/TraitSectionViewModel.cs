// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Nodes shown one after another.</summary>
internal sealed class TraitSectionViewModel(string? name) : TraitNodeViewModel(name)
{
    /// <summary>Updated in place, so children kept keep their controls.</summary>
    public ObservableCollection<TraitNodeViewModel> Children { get; } = [];

    public TraitSectionViewModel Update(IReadOnlyList<TraitNodeViewModel> children)
    {
        CollectionSync.To(Children, children);
        return this;
    }
}
