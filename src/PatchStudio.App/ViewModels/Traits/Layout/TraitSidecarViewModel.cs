// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>A button beside a dropdown that picks its value.</summary>
internal sealed class TraitSidecarViewModel(string label, string? description, Action pick)
{
    public string Label => label;

    public string? Description => description;

    public ReactiveCommand<Unit, Unit> Pick { get; } = ReactiveCommand.Create(pick);
}
