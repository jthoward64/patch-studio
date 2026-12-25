// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>One value in a chip's editor, with how many records have it and whether the chip takes it; the same one is kept as they change.</summary>
internal sealed class ChipValue : ReactiveObject
{
    private readonly FilterChip _chip;
    private readonly ChipFilters _filters;

    public ChipValue(FilterOffer offer, FilterChip chip, ChipFilters filters)
    {
        (Offer, _chip, _filters) = (offer, chip, filters);
        Toggle = ReactiveCommand.Create(() =>
        {
            if (!IsTaken)
            {
                _filters.Take(_chip, Offer);
            }
            else if (CanChange)
            {
                _chip.Drop(Offer);
            }
        });
        Refresh(offer);
    }

    public FilterOffer Offer { get; private set; }

    public string Label => Offer.Label;

    /// <summary>How many records have it; null for a value not counted.</summary>
    public string? CountText { get; private set; }

    public bool IsTaken { get; private set; }

    /// <summary>Whether it can be taken or taken off; a chip keeps its last value, as removing the chip is what its × does.</summary>
    public bool CanChange => !IsTaken || _chip.Values.Count > 1;

    /// <summary>Why it cannot be taken off, or more about it; null for neither.</summary>
    public string? Tip => CanChange ? Offer.Tip : Strings.ChipLastValue;

    public ReactiveCommand<Unit, Unit> Toggle { get; }

    /// <summary>Takes in its count and whether the chip takes it as they are now.</summary>
    /// <param name="offer">The value as now on offer.</param>
    public void Refresh(FilterOffer offer)
    {
        Offer = offer;
        CountText = offer.Counted && !offer.IsMissing ? _filters.CountOf(offer).Left.ToString(CultureInfo.CurrentCulture) : null;
        IsTaken = _chip.Values.Contains(offer);
        this.RaisePropertyChanged(nameof(Label));
        this.RaisePropertyChanged(nameof(CountText));
        this.RaisePropertyChanged(nameof(IsTaken));
        this.RaisePropertyChanged(nameof(CanChange));
        this.RaisePropertyChanged(nameof(Tip));
    }
}
