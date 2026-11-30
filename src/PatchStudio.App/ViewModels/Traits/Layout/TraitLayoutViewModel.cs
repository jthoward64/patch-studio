// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>One patcher's Traits for the selected records, as it lays them out.</summary>
/// <param name="title">The patcher's name.</param>
/// <param name="fold">Whether its Traits are open under its title.</param>
internal sealed class TraitLayoutViewModel(string title, Fold fold) : ReactiveObject
{
    public string Title => title;

    public Fold Fold => fold;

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
