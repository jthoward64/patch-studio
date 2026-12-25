// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Changes the values a chip takes, and whether it takes records with any, all or none of them.</summary>
internal sealed class ChipEditor(FilterChip chip, ChipFilters filters) : ReactiveObject
{
    // the values in the order they show, kept while it is open
    private List<ChipValue> _ordered = [];

    /// <summary>Whether its kind has other values to offer; the same meshes, for one, are not chosen from a list.</summary>
    public bool CanOpen
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether it shows; opening it puts the values taken first, then the most held.</summary>
    public bool IsOpen
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }
            field = value;
            _ordered = [];
            Search = "";
        }
    }

    /// <summary>Text the values shown hold.</summary>
    public string Search
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Refresh();
        }
    } = "";

    /// <summary>The values, under the heading of their section for a kind that has sections.</summary>
    public IReadOnlyList<object> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Why no other values show; null when they do.</summary>
    public string? NoneText
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool CanNeedAll => chip.Kind.Several;

    public bool CanNegate => chip.Kind.Negatable;

    /// <summary>Whether there is more than one way to take its values.</summary>
    public bool HasWays => CanNeedAll || CanNegate;

    /// <summary>What taking records with its values says; a kind taking them together says its name, as neither any nor all is meant.</summary>
    public string WithName => chip.Kind.TakesAll ? chip.Kind.Name : Strings.FacetAnyOf;

    public string? WithoutName => chip.Kind.TakesAll ? chip.Kind.NegatedName : Strings.FacetNoneOf;

    public bool TakesAny
    {
        get => !chip.IsNegated && !chip.NeedsAll;
        set
        {
            if (value)
            {
                (chip.NeedsAll, chip.IsNegated) = (false, false);
            }
        }
    }

    public bool TakesAll
    {
        get => !chip.IsNegated && chip.NeedsAll;
        set
        {
            if (value)
            {
                (chip.NeedsAll, chip.IsNegated) = (true, false);
            }
        }
    }

    public bool TakesNone
    {
        get => chip.IsNegated;
        set
        {
            if (value)
            {
                chip.IsNegated = true;
            }
        }
    }

    /// <summary>Takes in what is on offer and what the chip takes as they are now.</summary>
    public void Refresh()
    {
        List<FacetSection> sections = [.. filters.Flyout.Sections.Where(s => s.Kind == chip.Kind)];
        CanOpen = !chip.Kind.YesNo && sections.Count > 0;
        if (!IsOpen)
        {
            Rows = [];
            return;
        }
        this.RaisePropertyChanged(nameof(TakesAny));
        this.RaisePropertyChanged(nameof(TakesAll));
        this.RaisePropertyChanged(nameof(TakesNone));
        var offered = sections.SelectMany(s => s.Offers).ToDictionary(o => o.Key);
        // a value a saved filter names stays to be taken off though no record has it
        foreach (var value in chip.Values)
        {
            offered.TryAdd(value.Key, value);
        }
        List<ChipValue> kept = [.. _ordered.Where(v => offered.ContainsKey(v.Offer.Key))];
        foreach (var value in kept)
        {
            offered.Remove(value.Offer.Key, out var offer);
            value.Refresh(offer!);
        }
        _ordered =
        [
            .. kept,
            .. offered.Values.Select(o => new ChipValue(o, chip, filters))
                .OrderByDescending(v => v.IsTaken)
                .ThenByDescending(v => filters.CountOf(v.Offer).Held)
                .ThenBy(v => v.Label, StringComparer.CurrentCultureIgnoreCase),
        ];
        var shown = _ordered.Where(v => v.Offer.Holds(Search.Trim())).ToLookup(v => v.Offer.Section);
        List<object> rows =
        [
            .. sections.Select(s => s.Section).Prepend(null).Distinct().Where(shown.Contains)
                .SelectMany(s => s is null ? shown[s] : shown[s].Prepend<object>(new FacetHeading(chip.Kind.TitleOf(s)))),
        ];
        // a list like the one shown is left, so what shows it stays
        if (!Rows.SequenceEqual(rows))
        {
            Rows = rows;
        }
        NoneText = sections.FirstOrDefault(s => s.Pending) is { } pending ? pending.PendingText
            : rows.Count == 0 ? Formats.Format(Formats.ChipTypedNone, Search.Trim()) : null;
    }
}
