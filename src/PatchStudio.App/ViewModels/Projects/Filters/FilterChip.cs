// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A filter on the record list: the records with any of its values, or with all of them, or turned around, those with none.</summary>
internal sealed class FilterChip : ReactiveObject
{
    private readonly ChipFilters _filters;

    /// <param name="first">Its first value.</param>
    /// <param name="negated">Whether it starts turned around; ignored for a kind that cannot be.</param>
    /// <param name="filters">The filters it is one of.</param>
    public FilterChip(FilterOffer first, bool negated, ChipFilters filters)
    {
        _filters = filters;
        Kind = first.Kind;
        Values = [first];
        IsNegated = negated && Kind.Negatable;
        Flip = ReactiveCommand.Create(() => { IsNegated = !IsNegated; }, Observable.Return(Kind.Negatable));
        Editor = new ChipEditor(this, filters);
        Remove = ReactiveCommand.Create(() => filters.Remove(this));
    }

    public FilterKind Kind { get; }

    /// <summary>What it takes, in the order added.</summary>
    public IReadOnlyList<FilterOffer> Values
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Text));
            this.RaisePropertyChanged(nameof(ShortText));
            this.RaisePropertyChanged(nameof(Missing));
            this.RaisePropertyChanged(nameof(Tip));
            this.RaisePropertyChanged(nameof(FullTip));
            this.RaisePropertyChanged(nameof(FlipTip));
        }
    }

    /// <summary>Says which of its values the records listed lack, as a saved filter named them; null when it lacks none.</summary>
    public string? Missing => Values.Where(v => v.IsMissing).Select(v => v.Name).ToList() is { Count: > 0 } missing
        ? Formats.Format(Formats.ChipMissing, Punctuation.List(missing))
        : null;

    /// <summary>Whether it picks the records with none of its values.</summary>
    public bool IsNegated
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value && Kind.Negatable);
            this.RaisePropertyChanged(nameof(Text));
            this.RaisePropertyChanged(nameof(ShortText));
            this.RaisePropertyChanged(nameof(FlipName));
            this.RaisePropertyChanged(nameof(FullTip));
            this.RaisePropertyChanged(nameof(FlipTip));
        }
    }

    /// <summary>Whether it picks the records with all of its values rather than any; no matter while turned around, for a kind records have several values of.</summary>
    public bool NeedsAll
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value && Kind.Several);
            this.RaisePropertyChanged(nameof(Text));
            this.RaisePropertyChanged(nameof(FullTip));
            this.RaisePropertyChanged(nameof(FlipTip));
        }
    }

    /// <summary>Such as "Fits Race: Nord or Imperial", or "Doesn't Fit Race: Nord" turned around.</summary>
    public string Text => ChipText.Of(
        IsNegated ? Kind.NegatedName! : Kind.Name, [.. Values.Select(v => v.Name)],
        Kind.TakesAll ? Formats.ChipValuesAnd : NeedsAll && !IsNegated ? Formats.ChipValuesAll : Formats.ChipValuesOr);

    /// <summary>As <see cref="Text"/>, but the first value alone and how many more, such as "Fits Race: Nord +2".</summary>
    public string ShortText => ChipText.Short(IsNegated ? Kind.NegatedName! : Kind.Name, [.. Values.Select(v => v.Name)]);

    /// <summary>What <see cref="Flip"/> does; null when it cannot.</summary>
    public string? FlipName => !Kind.Negatable ? null : IsNegated ? Strings.ChipFlipToWith : Strings.ChipFlipToWithout;

    /// <summary>What its values' tips say; null when none has one.</summary>
    public string? Tip => Values.Select(v => v.Tip).OfType<string>().ToList() is { Count: > 0 } tips ? string.Join('\n', tips) : null;

    /// <summary>The whole text, which a narrow list cuts, then <see cref="Tip"/>.</summary>
    public string FullTip => Tip is { } tip ? $"{Text}\n{tip}" : Text;

    /// <summary>The whole text, then <see cref="FlipName"/>.</summary>
    public string FlipTip => FlipName is { } flip ? $"{Text}\n{flip}" : Text;

    /// <summary>Turns it around, for a kind that can be.</summary>
    public ReactiveCommand<Unit, Unit> Flip { get; }

    public ReactiveCommand<Unit, Unit> Remove { get; }

    public ChipEditor Editor { get; }

    /// <summary>Takes the value too, if it is of its kind and not taken already.</summary>
    public void Include(FilterOffer value)
    {
        if (value.Kind == Kind && !Values.Contains(value))
        {
            Values = [.. Values, value];
        }
    }

    /// <summary>Puts one value in the place of another it takes, as a saved value is found or found missing.</summary>
    public void Replace(FilterOffer old, FilterOffer value) => Values = [.. Values.Select(v => v.Equals(old) ? value : v)];

    /// <summary>Takes the value off, or the chip with its last.</summary>
    public void Drop(FilterOffer value)
    {
        Values = [.. Values.Where(v => !v.Equals(value))];
        if (Values.Count == 0)
        {
            _filters.Remove(this);
        }
    }
}
