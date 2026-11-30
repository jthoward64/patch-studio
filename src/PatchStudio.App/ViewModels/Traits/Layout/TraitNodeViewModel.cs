// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Part of a patcher's Traits as laid out for the selected records.</summary>
/// <param name="name">Shown as a subheader or label; null for none.</param>
internal abstract class TraitNodeViewModel(string? name) : ReactiveObject
{
    public string? Name => name;

    /// <summary>Spells out the short group names in <see cref="Name"/>; null when it has none.</summary>
    public string? Tip { get; set; }

    /// <summary>What its Traits mean in game, shown under its name; null for none.</summary>
    public string? Help { get; set; }

    /// <summary>Whether it sits beside the card after it where there is room for both.</summary>
    public bool SharesRowWithNext { get; set; }

    /// <summary>Says which mods every Trait under it needs that are not installed, shown once by its name; null otherwise.</summary>
    public string? Missing
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
