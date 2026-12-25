// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>
/// The Filters flyout: the kinds of filter at its left, and at its right the chosen one's values, or those of every kind that a search finds.
/// </summary>
internal sealed class FilterFlyout(ChipFilters filters) : ReactiveObject
{
    private readonly ObservableCollection<FacetEntry> _entries = [];
    private IReadOnlyList<FilterKind> _kinds = [];
    private FacetEntry? _chosen;
    private FacetEntry? _savedEntry;

    /// <summary>The kinds of filter the records listed can have, in order, whether or not any record left has a value; then the saved filters.</summary>
    public ReadOnlyObservableCollection<FacetEntry> Entries => field ??= new(_entries);

    /// <summary>Every section, a kind each, or a section of one such as a Trait group.</summary>
    public IReadOnlyList<FacetSection> Sections
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>What shows at the right: each section's heading, values and Show More.</summary>
    public IReadOnlyList<object> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The kind whose values show; null while a search shows every kind's.</summary>
    public FacetEntry? Selected
    {
        get => Searching ? null : _chosen;
        set
        {
            // the list has none selected while its items change or a search shows
            if (value is null || value == Selected)
            {
                return;
            }
            value.TurnToActive(Active);
            _chosen = value;
            // a search cleared lays out what it shows then
            if (Searching)
            {
                Search = "";
                return;
            }
            Reorder();
        }
    }

    /// <summary>Text the values shown hold, of every kind; empty to show the chosen kind's.</summary>
    public string Search
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Reorder();
        }
    } = "";

    public bool Searching => Search.Trim().Length > 0;

    /// <summary>Why nothing shows at the right; null when something does.</summary>
    public string? NoneText
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The saved filters, shown as the last entry; null for a list without any.</summary>
    public SavedFiltersViewModel? Saved
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _savedEntry = value is null ? null : new FacetEntry(() => Strings.SavedFilters, [], Reorder);
            ShowEntries();
        }
    }

    public bool SavedShown => Selected is { IsSaved: true };

    /// <summary>The kinds whose values show at the right.</summary>
    public IEnumerable<FilterKind> KindsShown => Searching ? _kinds : _kinds.Where(k => _chosen?.Shows(k) == true);

    /// <summary>Shows these kinds' sections; one is kept while it is among them, so its values keep their places.</summary>
    /// <param name="kinds">The kinds that apply, in order; one whose values come in sections gets one for each on offer.</param>
    /// <param name="offers">The values on offer.</param>
    /// <param name="waiting">The kinds whose values are not read yet.</param>
    public void Show(IReadOnlyList<FilterKind> kinds, IReadOnlyList<FilterOffer> offers, IReadOnlySet<FilterKind> waiting)
    {
        _kinds = kinds;
        var kept = Sections.ToDictionary(s => (s.Kind, s.Section));
        var offered = offers.ToLookup(o => (o.Kind, o.Section));
        var parts = offered.Select(o => o.Key).ToLookup(k => k.Kind, k => k.Section);
        List<FacetSection> sections =
        [
            .. kinds.SelectMany(k => k.InSections ? parts[k] : [null], (kind, section) => (Kind: kind, Section: section))
                .Select(k => kept.GetValueOrDefault(k) ?? new FacetSection(k.Kind, k.Section, filters)),
        ];
        foreach (var section in sections)
        {
            section.Take([.. offered[(section.Kind, section.Section)]], waiting.Contains(section.Kind));
        }
        Sections = sections;
        ShowEntries();
        Lay();
    }

    /// <summary>Puts each section's most held values first again, as when the flyout opens or other records are listed.</summary>
    public void Reorder()
    {
        foreach (var section in Sections)
        {
            section.Reorder();
        }
        Lay();
        this.RaisePropertyChanged(nameof(Selected));
        this.RaisePropertyChanged(nameof(SavedShown));
        this.RaisePropertyChanged(nameof(KindsShown));
    }

    /// <summary>Works out what shows at the right.</summary>
    public void Lay()
    {
        List<FacetSection> shown = [.. Sections.Where(s => KindsShown.Contains(s.Kind))];
        var among = Searching || shown.Count > 1;
        var named = false;
        foreach (var section in shown)
        {
            // a kind's sections share one chip, so the first alone offers it
            section.Lay(Search.Trim(), among, offersAll: !Searching && shown.First(s => s.Kind == section.Kind) == section);
            section.Titled = among && (!section.Kind.YesNo || (Searching && !named && section.Values.Count > 0));
            named |= section.Kind.YesNo && section.Titled;
        }
        List<object> rows = [.. shown.SelectMany(s => s.Rows)];
        // a list like the one shown is left, so what shows it stays
        if (!Rows.SequenceEqual(rows))
        {
            Rows = rows;
        }
        NoneText = Rows.Count > 0 || SavedShown ? null : Searching ? Formats.Format(Formats.ChipTypedNone, Search.Trim()) : Strings.FacetNone;
    }

    private void ShowEntries()
    {
        var kept = _entries.Where(e => !e.IsSaved).ToDictionary(e => e.Kinds[0]);
        List<FacetEntry> shown =
        [
            .. _kinds.GroupBy(k => (object?)k.Heading ?? k).Select(g => g.ToList())
                .Select(g => kept.GetValueOrDefault(g[0]) is { } entry && entry.Kinds.SequenceEqual(g) ? entry
                    : new FacetEntry(g[0].Heading is { } heading ? () => heading.Title : () => g[0].TitleOf(null), g, Reorder, g is [{ Heading.OneAtATime: true }, _])),
            .. _savedEntry is { } saved ? [saved] : Array.Empty<FacetEntry>(),
        ];
        // those gone taken out and those new put in place, the rest left, so the list keeps its selection
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            if (!shown.Contains(_entries[i]))
            {
                _entries.RemoveAt(i);
            }
        }
        for (var i = 0; i < shown.Count; i++)
        {
            if (i >= _entries.Count || _entries[i] != shown[i])
            {
                _entries.Insert(i, shown[i]);
            }
        }
        foreach (var entry in shown)
        {
            entry.Show(Active, !entry.IsSaved && !Sections.Any(s => s.HasValues && entry.Kinds.Contains(s.Kind)));
        }
        if (_chosen is null || !shown.Contains(_chosen))
        {
            _chosen = shown.FirstOrDefault(e => !e.IsSaved);
            this.RaisePropertyChanged(nameof(Selected));
            this.RaisePropertyChanged(nameof(SavedShown));
            this.RaisePropertyChanged(nameof(KindsShown));
        }
    }

    private int Active(FilterKind kind) => filters.Chips.Where(c => c.Kind == kind).Sum(c => c.Values.Count);
}
