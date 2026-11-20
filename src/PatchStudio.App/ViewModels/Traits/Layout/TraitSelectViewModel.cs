// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>A dropdown of Traits, with more specific choices under it.</summary>
internal sealed class TraitSelectViewModel(string? name) : TraitNodeViewModel(name)
{
    public TraitDropdownViewModel Dropdown { get; } = new();

    public TraitNodeViewModel? Refinement
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What is suggested of its Traits.</summary>
    public SuggestedLine Suggested { get; } = new();

    /// <summary>What its value replaced that the records' plugins gave, when it warns of that.</summary>
    public string? Warning
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public TraitSelectViewModel Update(TraitNodeViewModel? refinement, string? warning = null)
    {
        (Refinement, Warning) = (refinement, warning);
        return this;
    }
}
