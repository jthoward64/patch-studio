// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>One patcher's Traits for the selected records, as it lays them out.</summary>
internal sealed class TraitLayoutViewModel(string title) : ReactiveObject
{
    public string Title => title;

    public TraitNodeViewModel? Root
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Says which mods every one of its Traits needs that are not installed, shown once by its title; null otherwise.</summary>
    public string? Missing
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether it is marked for a moment, having been brought into view to show one of its Traits.</summary>
    public bool Revealed
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
