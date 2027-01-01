// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A section of the Filters flyout, and its heading: the values of one kind of filter, or of a section of one, the most held first.</summary>
internal sealed class FacetSection : ReactiveObject
{
    /// <summary>How many values of each section show among others before Show More.</summary>
    public const int Shown = 8;

    private readonly ChipFilters _filters;
    private readonly FacetMore _more;
    private IReadOnlyList<FilterOffer> _offers = [];
    // the values in the order they show, kept until it is ordered anew
    private List<FacetValue> _ordered = [];

    /// <param name="kind">Its kind.</param>
    /// <param name="section">The section of its kind, such as a Trait group; null for the whole kind.</param>
    /// <param name="filters">The filters it shows and changes.</param>
    public FacetSection(FilterKind kind, string? section, ChipFilters filters)
    {
        (Kind, Section, _filters, _more) = (kind, section, filters, new FacetMore(this));
        ToggleMore = ReactiveCommand.Create(() =>
        {
            ShowAll = !ShowAll;
            _filters.Flyout.Lay();
        });
    }

    public FilterKind Kind { get; }

    public string? Section { get; }

    /// <summary>Its values some record left holds, that are not counted or that filter.</summary>
    public IEnumerable<FilterOffer> Offers => _offers.Where(Matters);

    public string Title => Kind.YesNo ? Kind.Heading!.Title : Kind.TitleOf(Section);

    /// <summary>Whether its kind's values are costly to read and not read yet; they are read once it shows.</summary>
    public bool Pending
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What it says while its values are read.</summary>
    public string PendingText => Formats.Format(Formats.Reading, Title);

    /// <summary>Whether some record left holds one of its values or one filters.</summary>
    public bool HasValues { get; private set; }

    /// <summary>Whether its heading names it, as it shows among other sections; the yes or no kinds share the first one's.</summary>
    public bool Titled
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether its heading offers any or all of its values.</summary>
    public bool OffersAll
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether every value shows among others, not only the first few.</summary>
    public bool ShowAll { get; private set; }

    /// <summary>
    /// The values shown when last laid out: those matching the search that some record left has, that are not counted or that filter, the most held first.
    /// Each keeps its place as counts change, and any that filter past the first few come after them.
    /// </summary>
    public IReadOnlyList<FacetValue> Values { get; private set; } = [];

    /// <summary>What the row under the values says: Show N More, or Show Fewer; null with nothing more to show.</summary>
    public string? MoreText
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> ToggleMore { get; }

    /// <summary>Whether records are asked to have all of the values included rather than any.</summary>
    public bool NeedsAll
    {
        get => Included is { NeedsAll: true };
        set
        {
            if (Included is { } chip)
            {
                chip.NeedsAll = value;
            }
        }
    }

    /// <summary>Whether a value is included, so there is a chip for <see cref="NeedsAll"/> to change.</summary>
    public bool CanNeedAll => Kind.Several && Included is not null;

    /// <summary>What shows of it: its heading when it has something to say, its values and the row that shows more of them; nothing without any values.</summary>
    public IEnumerable<object> Rows
    {
        get
        {
            if (Pending || (Values.Count > 0 && (Titled || OffersAll)))
            {
                yield return this;
            }
            foreach (var value in Values)
            {
                yield return value;
            }
            if (MoreText is not null)
            {
                yield return _more;
            }
        }
    }

    private FilterChip? Included => _filters.ChipOf(Kind);

    /// <param name="offers">Its values on offer.</param>
    /// <param name="pending">Whether its values are not read yet.</param>
    public void Take(IReadOnlyList<FilterOffer> offers, bool pending)
    {
        (_offers, Pending) = (offers, pending);
        HasValues = pending || offers.Any(Matters);
    }

    /// <summary>Puts the most held first when next laid out, and shows only the first few again.</summary>
    public void Reorder() => (_ordered, ShowAll) = ([], false);

    /// <summary>Works out the values shown.</summary>
    /// <param name="search">Text they hold; empty for every value.</param>
    /// <param name="amongOthers">Whether other sections show with it.</param>
    /// <param name="offersAll">Whether it offers any or all of its values, if its kind can.</param>
    public void Lay(string search, bool amongOthers, bool offersAll)
    {
        this.RaisePropertyChanged(nameof(NeedsAll));
        this.RaisePropertyChanged(nameof(CanNeedAll));
        OffersAll = offersAll && Kind.Several;
        // those shown before keep their places for when they are read again
        if (Pending)
        {
            (Values, MoreText) = ([], null);
            return;
        }
        var offered = _offers.ToDictionary(o => o.Key);
        List<FacetValue> kept = [.. _ordered.Where(v => offered.ContainsKey(v.Offer.Key))];
        foreach (var value in kept)
        {
            offered.Remove(value.Offer.Key, out var offer);
            value.Refresh(offer!);
        }
        _ordered =
        [
            .. kept,
            .. offered.Values.Where(o => Kind.YesNo || Matters(o)).Select(o => new FacetValue(o, _filters))
                .OrderByDescending(v => v.Count.Held)
                .ThenBy(v => v.Label, StringComparer.CurrentCultureIgnoreCase),
        ];
        var matching = search.Length == 0 ? _ordered : [.. _ordered.Where(v => v.Offer.Holds(search))];
        Values = ShowAll || !amongOthers ? matching : [.. matching.Take(Shown), .. matching.Skip(Shown).Where(v => v.State != FacetState.Off)];
        MoreText = !amongOthers || matching.Count <= Shown ? null
            : ShowAll ? Strings.FacetShowFewer
            : matching.Count > Values.Count ? Formats.Format(Formats.FacetShowMore, matching.Count - Values.Count) : null;
    }

    private bool Matters(FilterOffer offer) => !offer.Counted || _filters.CountOf(offer).Held > 0 || _filters.StateOf(offer) != FacetState.Off;
}
