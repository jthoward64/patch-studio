// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>Whether a part of the Traits panel is open or folded away under its title.</summary>
internal sealed class Fold(bool open) : ReactiveObject
{
    public bool IsOpen
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = open;
}
