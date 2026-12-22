// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>The line of an acknowledgement nothing matches now.</summary>
internal sealed class UnusedItem(UnusedRowViewModel row) : HealthItem(null)
{
    public UnusedRowViewModel Row
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = row;
}
