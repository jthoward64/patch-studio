// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A filter on the record list: the records with any of its values, or turned around, those with none.</summary>
internal sealed class FilterChip : ReactiveObject
{
    private readonly Func<FilterKind, IReadOnlyList<FilterOffer>> _offers;
    private readonly Action<FilterChip> _remove;
    private readonly Pick _adding;

    /// <param name="first">Its first value.</param>
    /// <param name="negated">Whether it starts turned around; ignored for a kind that cannot be.</param>
    /// <param name="offers">The values offered for a kind.</param>
    /// <param name="remove">Takes it off the list.</param>
    public FilterChip(FilterOffer first, bool negated, Func<FilterKind, IReadOnlyList<FilterOffer>> offers, Action<FilterChip> remove)
    {
        Kind = first.Kind;
        Values = [first];
        IsNegated = negated && Kind.Negatable;
        (_offers, _remove) = (offers, remove);
        _adding = new(() => this.RaisePropertyChanged(nameof(Adding)));
        Flip = ReactiveCommand.Create(() => { IsNegated = !IsNegated; }, Observable.Return(Kind.Negatable));
        Remove = ReactiveCommand.Create(() => _remove(this));
        RemoveValue = ReactiveCommand.Create<FilterOffer>(TakeOff);
    }

    public FilterKind Kind { get; }

    /// <summary>What it takes any of, in the order added.</summary>
    public IReadOnlyList<FilterOffer> Values
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Text));
            this.RaisePropertyChanged(nameof(Choices));
            this.RaisePropertyChanged(nameof(CanVary));
        }
    }

    /// <summary>Whether it picks the records with none of its values.</summary>
    public bool IsNegated
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value && Kind.Negatable);
            this.RaisePropertyChanged(nameof(Text));
            this.RaisePropertyChanged(nameof(FlipName));
        }
    }

    /// <summary>Such as "Race: Nord or Imperial", or "Not Race: Nord" turned around.</summary>
    public string Text => ChipText.Of(IsNegated ? Kind.NegatedName! : Kind.Name, [.. Values.Select(v => v.Name)], Kind.TakesAll);

    /// <summary>What <see cref="Flip"/> does; null when it cannot.</summary>
    public string? FlipName => !Kind.Negatable ? null : IsNegated ? Strings.ChipFlipToWith : Strings.ChipFlipToWithout;

    /// <summary>The other values of its kind on offer.</summary>
    public IReadOnlyList<FilterOffer> Choices => [.. _offers(Kind).Where(o => !Values.Contains(o))];

    /// <summary>Whether it has values to add or to take off.</summary>
    public bool CanVary => Values.Count > 1 || Choices.Count > 0;

    /// <summary>None once a pick is added, so the picker shows none again.</summary>
    public FilterOffer? Adding
    {
        get => _adding.Value;
        set
        {
            if (value is not null)
            {
                Include(value);
            }
            _adding.Picked(value);
        }
    }

    /// <summary>Turns it around, for a kind that can be.</summary>
    public ReactiveCommand<Unit, Unit> Flip { get; }

    public ReactiveCommand<Unit, Unit> Remove { get; }

    /// <summary>Takes one value off; the last takes the chip off.</summary>
    public ReactiveCommand<FilterOffer, Unit> RemoveValue { get; }

    /// <summary>Takes the value too, if it is of its kind and not taken already.</summary>
    public void Include(FilterOffer value)
    {
        if (value.Kind == Kind && !Values.Contains(value))
        {
            Values = [.. Values, value];
        }
    }

    /// <summary>Tells it the values on offer changed.</summary>
    public void OffersChanged()
    {
        this.RaisePropertyChanged(nameof(Choices));
        this.RaisePropertyChanged(nameof(CanVary));
    }

    private void TakeOff(FilterOffer value)
    {
        Values = [.. Values.Where(v => !v.Equals(value))];
        if (Values.Count == 0)
        {
            _remove(this);
        }
    }
}
