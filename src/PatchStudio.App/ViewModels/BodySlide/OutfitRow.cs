// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>An outfit to choose by itself.</summary>
/// <param name="outfit">The outfit.</param>
/// <param name="chosen">Whether it is chosen by itself.</param>
/// <param name="grouped">Whether a chosen group has it.</param>
/// <param name="choose">Told when the user chooses it or not.</param>
internal sealed class OutfitRow(Outfit outfit, Func<bool> chosen, Func<bool> grouped, Action<bool> choose) : ReactiveObject
{
    public Outfit Outfit => outfit;

    public string Name => outfit.Id.Name;

    public string File => outfit.Id.File;

    public bool IsChosen
    {
        get => chosen();
        set => choose(value);
    }

    /// <summary>Whether a chosen group brings it in.</summary>
    public bool InGroup => grouped();

    /// <summary>Shows the choice as it is now.</summary>
    public void Refresh()
    {
        this.RaisePropertyChanged(nameof(IsChosen));
        this.RaisePropertyChanged(nameof(InGroup));
    }
}
