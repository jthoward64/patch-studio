// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>A group of outfits to choose.</summary>
/// <param name="name">Its name.</param>
/// <param name="count">How many outfits it has.</param>
/// <param name="chosen">Whether it is chosen.</param>
/// <param name="choose">Told when the user chooses it or not.</param>
internal sealed class OutfitGroupRow(string name, int count, Func<bool> chosen, Action<OutfitGroupRow, bool> choose) : ReactiveObject
{
    public string Name => name;

    public int Count => count;

    public bool IsChosen
    {
        get => chosen();
        set => choose(this, value);
    }

    /// <summary>Shows the choice as it is now.</summary>
    public void Refresh() => this.RaisePropertyChanged(nameof(IsChosen));
}
