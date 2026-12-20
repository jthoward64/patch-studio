// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.RestoredFields;

/// <summary>A row of the Restored Fields picker: a winning plugin, a record or a field.</summary>
internal abstract class PickNode : ReactiveObject
{
    public abstract string Label { get; }

    /// <summary>Whether its fields are given back; null when some are and some are not.</summary>
    public abstract bool? IsOn { get; set; }

    /// <summary>The group it is listed in; null for a winning plugin.</summary>
    public GroupPickNode? Parent { get; set; }

    /// <summary>Whether the search leaves it listed.</summary>
    public bool IsShown
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;
}
