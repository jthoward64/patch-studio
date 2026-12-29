// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>Outfits that write one file, of which the user picks one.</summary>
/// <param name="tie">The outfits.</param>
/// <param name="picked">The one picked; null while none is.</param>
/// <param name="pick">Told when the user picks another.</param>
internal sealed class TieRow(OutfitsTied tie, Func<OutfitsTied, Outfit?> picked, Action<OutfitsTied, Outfit> pick) : ReactiveObject
{
    public OutfitsTied Tie => tie;

    public string Output => tie.Output;

    public IReadOnlyList<Outfit> Outfits => tie.Outfits;

    public Outfit? Picked
    {
        get => picked(tie);
        set
        {
            // a drop-down scrolled to another row can still give null or an outfit of the one before
            if (value is not null && value != Picked && tie.Outfits.Contains(value))
            {
                pick(tie, value);
            }
        }
    }

    /// <summary>Shows the pick as it is now.</summary>
    public void Refresh() => this.RaisePropertyChanged(nameof(Picked));
}
