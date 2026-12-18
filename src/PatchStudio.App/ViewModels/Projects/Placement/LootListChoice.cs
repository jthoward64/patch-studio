// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records.Placement;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Placement;

/// <summary>A broad loot list to add the new list to, or not.</summary>
internal sealed class LootListChoice(LootList list) : ReactiveObject
{
    public LootList List { get; } = list;

    public string Label { get; } = list.EditorId ?? list.List.ToString();

    public int Mods => List.Mods;

    public bool Tick
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
