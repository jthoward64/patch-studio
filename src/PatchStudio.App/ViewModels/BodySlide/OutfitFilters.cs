// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>The outfit list's filters: its search and chips.</summary>
internal sealed class OutfitFilters : ChipFilters
{
    private readonly BehaviorSubject<Func<OutfitRow, bool>> _passing = new(_ => true);
    private readonly IDisposable _following;
    private IReadOnlyList<OutfitRow> _rows = [];
    private IReadOnlyList<FilterOffer> _offers = [];

    public OutfitFilters() => _following = Changes.Skip(1).Subscribe(_ => Refresh());

    /// <summary>Tells the outfits listed, anew whenever that may have changed.</summary>
    public IObservable<Func<OutfitRow, bool>> Passing => _passing;

    /// <summary>Text an outfit's name or file holds.</summary>
    public string Search
    {
        get;
        set
        {
            field = value.Trim();
            Refresh();
        }
    } = "";

    /// <param name="rows">Every outfit.</param>
    /// <param name="offers">What they can be filtered by.</param>
    public void Show(IReadOnlyList<OutfitRow> rows, IReadOnlyList<FilterOffer> offers)
    {
        (_rows, _offers) = (rows, offers);
        Refresh();
    }

    /// <summary>Filters and counts again, as after the active layer changed.</summary>
    public void Refresh()
    {
        var counts = new Dictionary<(FilterKind, object), int>();
        foreach (var kind in OutfitFilterKinds.All)
        {
            // outfits that differ in nothing a filter tells are counted together
            foreach (var same in _rows.Where(r => Passes(r, kind)).GroupBy(r => (r.Membership, r.InLayer, r.IsTied)))
            {
                var count = same.Count();
                foreach (var key in OutfitFilterKinds.KeysOf(kind, same.First()))
                {
                    counts[(kind, key)] = counts.GetValueOrDefault((kind, key)) + count;
                }
            }
        }
        Counts = counts;
        ShowSections();
        _passing.OnNext(r => Passes(r, null));
    }

    protected override void ShowSections() => ShowSections(OutfitFilterKinds.All.Select(k => (k, (string?)null)), _offers, new HashSet<FilterKind>());

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _following.Dispose();
            _passing.Dispose();
        }
        base.Dispose(disposing);
    }

    private bool Passes(OutfitRow row, FilterKind? less) =>
        (Search.Length == 0 || row.Name.Contains(Search, StringComparison.CurrentCultureIgnoreCase) || row.File.Contains(Search, StringComparison.CurrentCultureIgnoreCase))
        && Chips.All(c => c.Kind == less || c.Values.Any(v => OutfitFilterKinds.Has(row, v)) != c.IsNegated);
}
