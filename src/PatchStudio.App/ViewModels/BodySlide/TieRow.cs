// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>Outfits that write one file, of which the user picks one.</summary>
internal sealed class TieRow(OutfitsTied tie, Action<OutfitsTied, Outfit> pick)
{
    public string Output => tie.Output;

    public IReadOnlyList<Outfit> Outfits => tie.Outfits;

    public Outfit? Picked
    {
        get => null;
        set
        {
            if (value is not null)
            {
                pick(tie, value);
            }
        }
    }
}
