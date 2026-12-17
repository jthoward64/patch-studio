// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>A button beside a dropdown that changes its value.</summary>
internal sealed class TraitSidecarViewModel(string label, string? description, Action pick, bool enabled = true)
{
    public string Label => label;

    public string? Description => description;

    public ReactiveCommand<Unit, Unit> Pick { get; } = ReactiveCommand.Create(pick, Observable.Return(enabled));
}
