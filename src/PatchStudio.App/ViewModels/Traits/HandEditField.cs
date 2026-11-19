// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A part of the selected records the user sets by hand: whether they have it, and whether they hold different values.</summary>
/// <param name="label">What it is.</param>
internal abstract class HandEditField(string label) : ReactiveObject, ISkippable
{
    public string Label { get; } = label;

    /// <inheritdoc />
    public string? Skipped
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether any selected record has it.</summary>
    public bool Applies
    {
        get;
        protected set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the records hold different values.</summary>
    public bool Mixed
    {
        get;
        protected set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Placeholder));
        }
    }

    public string? Placeholder => Mixed ? Strings.TraitsMixed : null;
}
