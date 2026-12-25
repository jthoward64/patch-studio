// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>
/// The filters suggested for what is typed into the search: the values holding it under their kinds, those costly to read last, so that they come in below
/// the rest once read.
/// </summary>
internal sealed class FilterSuggestions : ReactiveObject, IDisposable
{
    /// <summary>How many values show under each heading before Show More.</summary>
    public const int Shown = 4;

    // one letter is in nearly everything
    private const int Least = 2;

    private readonly RecordFilters _filters;
    private readonly Action _clear;
    private readonly IDisposable _following;
    private readonly HashSet<string> _expanded = [];
    // those shown, kept so what shows them stays
    private readonly Dictionary<FilterOffer, FacetValue> _values = [];
    private bool _typing;

    /// <param name="filters">The filters it adds to.</param>
    /// <param name="clear">Clears the search, as one of them is chosen in its place.</param>
    public FilterSuggestions(RecordFilters filters, Action clear)
    {
        (_filters, _clear) = (filters, clear);
        _following = filters.Flyout.WhenAnyValue(f => f.Sections).Subscribe(_ => Refresh());
    }

    /// <summary>Whether the search has the focus; text put there otherwise suggests nothing.</summary>
    public bool Focused
    {
        get;
        set
        {
            field = value;
            if (!value)
            {
                Dismiss();
            }
        }
    }

    /// <summary>What the search holds.</summary>
    public string Text
    {
        get;
        set
        {
            field = value;
            _typing = Focused;
            _expanded.Clear();
            Highlighted = null;
            Refresh();
        }
    } = "";

    /// <summary>Whether filters are looked for, so those costly to read are wanted too.</summary>
    public bool Asking
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool IsOpen
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What shows: the search as text, then headings, the values under each and what shows more of them.</summary>
    public IReadOnlyList<object> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The row the arrow keys are at, which Enter chooses; null for none.</summary>
    public object? Highlighted
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Suggests nothing until more is typed.</summary>
    public void Dismiss()
    {
        _typing = false;
        Highlighted = null;
        Refresh();
    }

    /// <summary>Highlights the next row that can be chosen, or the one before; before the first is none.</summary>
    public void Move(bool down)
    {
        List<object> rows = [.. Rows.Where(r => r is SuggestedText or FacetValue or SuggestedMore)];
        var at = (Highlighted is null ? -1 : rows.IndexOf(Highlighted)) + (down ? 1 : -1);
        Highlighted = at < 0 ? null : rows[Math.Min(at, rows.Count - 1)];
    }

    /// <summary>Filters by the value, or without it for a search typed to exclude; shows more; or leaves the search as text.</summary>
    public void Choose(object? row)
    {
        if (row is FacetValue value)
        {
            var state = FilterQuery.Split(Text) is { Negated: true } && value.CanExclude ? FacetState.Exclude : FacetState.Include;
            if (value.State != state)
            {
                _filters.Set(value.Offer, state);
            }
            Chosen();
        }
        else if (row is SuggestedMore more)
        {
            var at = Rows.ToList().IndexOf(more);
            _ = _expanded.Add(more.Heading);
            var highlit = Highlighted is not null;
            Refresh();
            Highlighted = highlit ? Rows[at] : null;
        }
        else if (row is SuggestedText)
        {
            Dismiss();
        }
    }

    public void Dispose() => _following.Dispose();

    private void Chosen()
    {
        Dismiss();
        _clear();
    }

    private void Refresh()
    {
        var typed = FilterQuery.Split(Text);
        Asking = _typing && (typed is not null || Text.Trim().Length >= Least);
        if (!Asking)
        {
            (IsOpen, Rows) = (false, []);
            _values.Clear();
            return;
        }
        var search = typed?.Value ?? Text.Trim();
        List<FacetSection> sections = [.. _filters.Flyout.Sections.Where(s => typed is null || s.Kind == typed.Value.Kind).OrderBy(s => _filters.IsCostly(s.Kind))];
        List<object> found = [];
        foreach (var group in sections.GroupBy(s => s.Title))
        {
            List<FilterOffer> matching =
            [
                .. group.SelectMany(s => s.Offers).Where(o => o.Holds(search))
                    .OrderByDescending(o => _filters.CountOf(o).Held)
                    .ThenBy(o => o.Label, StringComparer.CurrentCultureIgnoreCase),
            ];
            if (matching.Count == 0)
            {
                continue;
            }
            var shown = _expanded.Contains(group.Key) ? matching.Count : Math.Min(Shown, matching.Count);
            found.Add(new FacetHeading(group.Key));
            found.AddRange(matching.Take(shown).Select(ValueOf));
            if (shown < matching.Count)
            {
                found.Add(new SuggestedMore(group.Key, Formats.Format(Formats.FacetShowMore, matching.Count - shown)));
            }
        }
        if ((found.Count > 0 || typed is not null) && sections.Where(s => s.Pending).Select(s => s.Title).Distinct().ToList() is { Count: > 0 } reading)
        {
            found.Add(new SuggestedNote(Formats.Format(Formats.Reading, Punctuation.List(reading))));
        }
        var rows = found.Count == 0 || typed is not null ? found : [new SuggestedText(search), .. found];
        // a list like the one shown is left, so what shows it stays
        if (!Rows.SequenceEqual(rows))
        {
            Rows = rows;
        }
        if (Highlighted is not null && !rows.Contains(Highlighted))
        {
            Highlighted = null;
        }
        IsOpen = rows.Count > 0;
    }

    private FacetValue ValueOf(FilterOffer offer)
    {
        if (_values.TryGetValue(offer, out var value))
        {
            value.Refresh(offer);
            return value;
        }
        return _values[offer] = new FacetValue(offer, _filters, Chosen);
    }
}
