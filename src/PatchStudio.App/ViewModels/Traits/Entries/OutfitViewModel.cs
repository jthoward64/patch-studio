// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Entries;

/// <summary>An outfit link of the selected NPCs, and what set it.</summary>
/// <param name="link">Picks the outfit.</param>
internal sealed class OutfitViewModel(RecordLinkViewModel link) : ReactiveObject
{
    public RecordLinkViewModel Link => link;

    /// <summary>The plugins, Traits, project or frameworks that set it.</summary>
    public string? Source
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Each runtime rule among them, with its mod and line; null for none.</summary>
    public string? SourceTip
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
