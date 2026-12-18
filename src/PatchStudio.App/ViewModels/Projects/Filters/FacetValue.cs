// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>One value in a section of the Filters flyout, with how many records have it and whether it filters.</summary>
/// <param name="offer">The value.</param>
/// <param name="count">How many listed records have it, with every other kind's filters applied.</param>
/// <param name="state">Whether it filters, and which way.</param>
/// <param name="cycle">Steps it to its next state.</param>
internal sealed class FacetValue(FilterOffer offer, int count, FacetState state, Action<FilterOffer> cycle)
{
    public FilterOffer Offer => offer;

    public string Label => offer.Label;

    public int Count => count;

    /// <summary>The count as shown; null for a value not counted.</summary>
    public string? CountText => offer.Counted ? count.ToString(System.Globalization.CultureInfo.CurrentCulture) : null;

    /// <summary>Whether no record left has it, so it is shown faint.</summary>
    public bool IsEmpty => offer.Counted && count == 0;

    public FacetState State => state;

    /// <summary><c>+</c> where it keeps the records with it, <c>−</c> where it keeps those without.</summary>
    public string Mark => state switch
    {
        FacetState.Include => "+",
        FacetState.Exclude => "\u2212",
        _ => "",
    };

    public bool IsIncluded => state == FacetState.Include;

    public bool IsExcluded => state == FacetState.Exclude;

    /// <summary>What screen readers say: the value and whether it takes the records with it or without it.</summary>
    public string AccessibleName => state switch
    {
        FacetState.Include => Formats.Format(Formats.FacetIncluded, Label),
        FacetState.Exclude => Formats.Format(Formats.FacetExcluded, Label),
        _ => Label,
    };

    /// <summary>What clicking it does next, or what a value not counted is.</summary>
    public string Tip => !offer.Counted && offer.Tip is { } tip ? tip : offer.Kind.Negatable ? Strings.FacetCycleTip : Strings.FacetToggleTip;

    public ReactiveCommand<Unit, Unit> Toggle { get; } = ReactiveCommand.Create(() => cycle(offer));
}
