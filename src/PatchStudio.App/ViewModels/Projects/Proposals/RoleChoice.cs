// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Proposals;

/// <summary>An alternative of a role, ticked to be one of those the outfit picks from.</summary>
internal sealed class RoleChoice(IReadOnlyList<FormKey> pieces, string label) : ReactiveObject
{
    public IReadOnlyList<FormKey> Pieces { get; } = pieces;

    public string Label { get; } = label;

    public bool Tick
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
