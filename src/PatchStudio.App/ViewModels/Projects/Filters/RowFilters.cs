// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Subjects;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A list's filters: its search and chips over rows of one kind.</summary>
internal abstract class RowFilters<TRow> : ChipFilters
{
    private readonly BehaviorSubject<Func<TRow, bool>> _passing = new(_ => true);
    private readonly IDisposable _following;
    private IReadOnlyList<TRow> _rows = [];
    private IReadOnlyList<FilterOffer> _offers = [];

    protected RowFilters() => _following = Changes.Skip(1).Subscribe(_ => Refresh());

    /// <summary>Tells the rows listed, anew whenever that may have changed.</summary>
    public IObservable<Func<TRow, bool>> Passing => _passing;

    /// <summary>Text a row holds.</summary>
    public string Search
    {
        get;
        set
        {
            field = value.Trim();
            Refresh();
        }
    } = "";

    /// <summary>What it filters by, in the order the Filters flyout shows them.</summary>
    protected abstract IReadOnlyList<FilterKind> Kinds { get; }

    /// <param name="rows">Every row.</param>
    /// <param name="offers">What they can be filtered by.</param>
    public void Show(IReadOnlyList<TRow> rows, IReadOnlyList<FilterOffer> offers)
    {
        (_rows, _offers) = (rows, offers);
        Refresh();
    }

    /// <summary>Filters and counts again, as after the rows changed.</summary>
    public void Refresh()
    {
        var counts = new Dictionary<(FilterKind, object), int>();
        // alike rows pass or fail every chip together
        var alike = _rows.Where(Searched).GroupBy(Alike).Select(g => (Row: g.First(), Count: g.Count())).ToList();
        foreach (var kind in Kinds)
        {
            foreach (var (row, count) in alike.Where(a => Chipped(a.Row, kind)))
            {
                foreach (var key in KeysOf(kind, row))
                {
                    counts[(kind, key)] = counts.GetValueOrDefault((kind, key)) + count;
                }
            }
        }
        Counts = counts;
        ShowSections();
        _passing.OnNext(r => Passes(r, null));
    }

    /// <returns>The same for rows that differ in nothing a filter tells, so they are counted together.</returns>
    protected abstract object Alike(TRow row);

    /// <returns>The keys of a kind's values the row has.</returns>
    protected abstract IEnumerable<object> KeysOf(FilterKind kind, TRow row);

    protected virtual bool Has(TRow row, FilterOffer value) => KeysOf(value.Kind, row).Contains(value.Key);

    protected abstract bool Holds(TRow row, string search);

    protected override void ShowSections() => ShowSections(Kinds.Select(k => (k, (string?)null)), _offers, new HashSet<FilterKind>());

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _following.Dispose();
            _passing.Dispose();
        }
        base.Dispose(disposing);
    }

    private bool Passes(TRow row, FilterKind? less) => Searched(row) && Chipped(row, less);

    private bool Searched(TRow row) => Search.Length == 0 || Holds(row, Search);

    private bool Chipped(TRow row, FilterKind? less) => Chips.All(c => c.Kind == less || c.Values.Any(v => Has(row, v)) != c.IsNegated);
}
