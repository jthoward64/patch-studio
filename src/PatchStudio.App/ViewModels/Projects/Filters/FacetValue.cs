// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>One value in the Filters flyout, with how many records have it and whether it filters; the same one is kept as they change.</summary>
internal sealed class FacetValue : ReactiveObject
{
    private readonly ChipFilters _filters;
    private readonly Action? _chosen;

    /// <param name="offer">The value.</param>
    /// <param name="filters">The filters it changes.</param>
    /// <param name="chosen">Told each time a click changed whether it filters.</param>
    public FacetValue(FilterOffer offer, ChipFilters filters, Action? chosen = null)
    {
        (Offer, _filters, _chosen) = (offer, filters, chosen);
        Toggle = Setting(FacetState.Include, FacetState.Exclude);
        Include = Setting(FacetState.Include);
        Exclude = Setting(FacetState.Exclude);
        Refresh(offer);
    }

    public FilterOffer Offer { get; private set; }

    public string Label => Offer.Label;

    public FacetCount Count { get; private set; }

    /// <summary>The count as shown; null for a value not counted.</summary>
    public string? CountText => Offer.Counted ? Count.Left.ToString(CultureInfo.CurrentCulture) : null;

    /// <summary>Whether no record left has it, so it is shown faint.</summary>
    public bool IsEmpty => Offer.Counted && Count.Left == 0;

    public FacetState State { get; private set; }

    public bool IsIncluded => State == FacetState.Include;

    public bool IsExcluded => State == FacetState.Exclude;

    public bool CanExclude => Offer.Kind.Negatable;

    /// <summary>What screen readers say: the value and whether it takes the records with it or without it.</summary>
    public string AccessibleName => State switch
    {
        FacetState.Include => Formats.Format(Formats.FacetIncluded, Label),
        FacetState.Exclude => Formats.Format(Formats.FacetExcluded, Label),
        _ => Label,
    };

    public string IncludeName => Formats.Format(Formats.FacetInclude, Label);

    public string ExcludeName => Formats.Format(Formats.FacetExclude, Label);

    /// <summary>What clicking it does, or what a value not counted is.</summary>
    public string Tip => !Offer.Counted && Offer.Tip is { } tip ? tip : Strings.FacetToggleTip;

    /// <summary>Takes the records with it, or stops filtering by it.</summary>
    public ReactiveCommand<Unit, Unit> Toggle { get; }

    /// <summary>Takes the records with it, or stops doing so.</summary>
    public ReactiveCommand<Unit, Unit> Include { get; }

    /// <summary>Takes the records without it, or stops doing so.</summary>
    public ReactiveCommand<Unit, Unit> Exclude { get; }

    /// <summary>Takes in its count and whether it filters as they are now.</summary>
    /// <param name="offer">The value as now on offer.</param>
    public void Refresh(FilterOffer offer)
    {
        var (count, state, label) = (_filters.CountOf(offer), _filters.StateOf(offer), Label);
        var (counted, stated) = (count != Count || offer.Counted != Offer.Counted, state != State);
        (Offer, Count, State) = (offer, count, state);
        if (counted)
        {
            this.RaisePropertyChanged(nameof(CountText));
            this.RaisePropertyChanged(nameof(IsEmpty));
        }
        if (stated)
        {
            this.RaisePropertyChanged(nameof(IsIncluded));
            this.RaisePropertyChanged(nameof(IsExcluded));
        }
        if (label != Label)
        {
            this.RaisePropertyChanged(nameof(Label));
            this.RaisePropertyChanged(nameof(IncludeName));
            this.RaisePropertyChanged(nameof(ExcludeName));
        }
        if (stated || label != Label)
        {
            this.RaisePropertyChanged(nameof(AccessibleName));
        }
    }

    // the state clicking sets, or off from any state it takes off
    private ReactiveCommand<Unit, Unit> Setting(FacetState state, FacetState? alsoOff = null) =>
        ReactiveCommand.Create(() =>
        {
            _filters.Set(Offer, State == state || State == alsoOff ? FacetState.Off : state);
            _chosen?.Invoke();
        });
}
