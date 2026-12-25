// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A section of the Filters flyout: the values of one kind of filter, or of a section of one, the most held first.</summary>
internal sealed class FacetSection : ReactiveObject
{
    /// <summary>How many values show before Show More.</summary>
    public const int Shown = 8;

    private readonly ChipFilters _filters;
    private IReadOnlyList<FilterOffer> _offers = [];
    // how many of its values filtered when last shown
    private int _active;
    // whether the values shown are left from before, put in order only once it is open
    private bool _stale;

    /// <param name="kind">Its kind.</param>
    /// <param name="section">The section of its kind, such as a Trait group; null for the whole kind.</param>
    /// <param name="filters">The filters it shows and changes.</param>
    public FacetSection(FilterKind kind, string? section, ChipFilters filters)
    {
        (Kind, Section, _filters) = (kind, section, filters);
        ToggleMore = ReactiveCommand.Create(() => { ShowAll = !ShowAll; });
    }

    public FilterKind Kind { get; }

    public string? Section { get; }

    public string Title => Kind.TitleOf(Section);

    public bool IsExpanded
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (value && _stale)
            {
                Refresh();
            }
            _filters.SectionToggled();
        }
    }

    /// <summary>Whether its kind's values are costly to read and not read yet; they are read once it opens.</summary>
    public bool Pending
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What it says while its values are read.</summary>
    public string PendingText => Formats.Format(Formats.Reading, Title);

    /// <summary>Text the values shown hold; empty for every value.</summary>
    public string Search
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Refresh();
        }
    } = "";

    /// <summary>Whether every value matching <see cref="Search"/> shows, not only the first few.</summary>
    public bool ShowAll
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Refresh();
        }
    }

    /// <summary>
    /// The values shown: those matching the search that some record left has, that are not counted or that filter, the most held first; any that filter past
    /// the first few come after them, so choosing one never moves another.
    /// </summary>
    public IReadOnlyList<FacetValue> Values
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Whether some record left holds one of its values or one filters, whatever its search; it shows only then.</summary>
    public bool HasValues
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether it has values enough to search.</summary>
    public bool Searchable
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>How many active values it has, for its header.</summary>
    public string Header
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>What the button under the values says: Show N More, or Show Fewer; null with nothing more to show.</summary>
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

    private FilterChip? Included => _filters.ChipOf(Kind);

    /// <param name="offers">Its values on offer.</param>
    /// <param name="pending">Whether its values are not read yet.</param>
    public void Show(IReadOnlyList<FilterOffer> offers, bool pending = false)
    {
        (_offers, Pending) = (offers, pending);
        Refresh();
    }

    private void Refresh()
    {
        this.RaisePropertyChanged(nameof(NeedsAll));
        this.RaisePropertyChanged(nameof(CanNeedAll));
        List<FacetValue> values =
            [.. _offers.Select(o => new FacetValue(o, _filters.CountOf(o), _filters.StateOf(o), _filters.Cycle)).Where(v => v.Count.Held > 0 || !v.Offer.Counted || v.State != FacetState.Off)];
        var active = values.Count(v => v.State != FacetState.Off);
        Header = active > 0 ? Punctuation.Qualified(Title, active) : Title;
        HasValues = Pending || values.Count > 0;
        Searchable = values.Count > Shown;
        // a section opens when one of its values starts to filter, as from a typed filter or a chip
        var opens = active > 0 && _active == 0;
        _active = active;
        if (!IsExpanded || opens)
        {
            _stale = true;
            if (opens)
            {
                IsExpanded = true;
            }
            return;
        }
        _stale = false;
        List<FacetValue> matching =
        [
            .. values.Where(v => Search.Length == 0 || v.Offer.Terms.Any(t => t.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase)))
                .OrderByDescending(v => v.Count.Held)
                .ThenBy(v => v.Label, StringComparer.CurrentCultureIgnoreCase),
        ];
        Values = ShowAll ? matching : [.. matching.Take(Shown), .. matching.Skip(Shown).Where(v => v.State != FacetState.Off)];
        MoreText = matching.Count <= Shown ? null : ShowAll ? Strings.FacetShowFewer : matching.Count > Values.Count ? Formats.Format(Formats.FacetShowMore, matching.Count - Values.Count) : null;
    }
}
