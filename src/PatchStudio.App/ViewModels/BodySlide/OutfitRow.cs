// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>An outfit in the list.</summary>
/// <param name="outfit">The outfit.</param>
/// <param name="membership">The groups it is in.</param>
internal sealed class OutfitRow(Outfit outfit, OutfitMembership membership) : ReactiveObject
{
    public Outfit Outfit => outfit;

    public OutfitMembership Membership => membership;

    public string Name => outfit.Id.Name;

    public string File => outfit.Id.File;

    public string Groups => membership.Text;

    /// <summary>Whether the active layer has it built, once nothing is wrong with it.</summary>
    public bool InLayer
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether it and another the active layer has write one file, and neither is picked.</summary>
    public bool IsTied
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
