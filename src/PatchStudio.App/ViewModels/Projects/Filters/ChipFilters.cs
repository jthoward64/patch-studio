// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>
/// A list's filters: the chips every row shown passes, which are the one record of what filters, and the Filters flyout's sections, each value counted
/// with every other kind's chips applied.
/// </summary>
internal abstract class ChipFilters : ReactiveObject, IDisposable
{
    private readonly ObservableCollection<FilterChip> _chips = [];
    private readonly ObservableCollection<FacetSection> _sections = [];
    private readonly Dictionary<FilterChip, IDisposable> _following = [];
    private readonly BehaviorSubject<int> _changes = new(0);

    protected ChipFilters()
    {
        Chips = new(_chips);
        Sections = new(_sections);
        ClearAll = ReactiveCommand.Create(() =>
        {
            foreach (var chip in _chips.ToList())
            {
                Remove(chip);
            }
        });
    }

    public ReadOnlyObservableCollection<FilterChip> Chips { get; }

    public bool HasChips => _chips.Count > 0;

    /// <summary>The Filters flyout's sections, a kind each, or a section of one such as a Trait group.</summary>
    public ReadOnlyObservableCollection<FacetSection> Sections { get; }

    /// <summary>What the Filters button says: how many values filter, when any do.</summary>
    public string ButtonText => _chips.Sum(c => c.Values.Count) is > 0 and var active ? Formats.Format(Formats.RecordsFiltersActive, active) : Strings.RecordsFilters;

    /// <summary>Takes every chip off.</summary>
    public ReactiveCommand<Unit, Unit> ClearAll { get; }

    /// <summary>Counts the chips' changes.</summary>
    protected IObservable<int> Changes => _changes;

    /// <summary>How many rows have each value.</summary>
    protected IReadOnlyDictionary<(FilterKind Kind, object Key), FacetCount> Counts { get; set; } = new Dictionary<(FilterKind, object), FacetCount>();

    /// <returns>A new chip for the value, which every row shown then passes too.</returns>
    public FilterChip Add(FilterOffer value, bool negated = false)
    {
        var chip = new FilterChip(value, negated, Remove);
        _following[chip] = chip.WhenAnyValue(c => c.Values, c => c.IsNegated, c => c.NeedsAll).Skip(1).Subscribe(_ => ChipsChanged());
        _chips.Add(chip);
        ChipsChanged();
        return chip;
    }

    public void Remove(FilterChip chip)
    {
        if (_following.Remove(chip, out var following))
        {
            following.Dispose();
            _chips.Remove(chip);
            ChipsChanged();
        }
    }

    /// <returns>Whether the chips take the rows with the value, those without it, or neither.</returns>
    public FacetState StateOf(FilterOffer value) =>
        _chips.Where(c => c.Values.Contains(value)).Select(c => c.IsNegated ? FacetState.Exclude : FacetState.Include).DefaultIfEmpty(FacetState.Off).First();

    /// <summary>Steps the value from off to taking the rows with it, then, for a kind that can be turned around, those without it, then off again.</summary>
    public void Cycle(FilterOffer value) => Set(value, StateOf(value) switch
    {
        FacetState.Off => FacetState.Include,
        FacetState.Include when value.Kind.Negatable => FacetState.Exclude,
        _ => FacetState.Off,
    });

    /// <summary>
    /// Takes the value off every chip, then onto its kind's chip of rows with any such value, or of those with none; a kind taking its values together
    /// gets a chip of its own for each value turned around.
    /// </summary>
    public void Set(FilterOffer value, FacetState state)
    {
        foreach (var chip in _chips.Where(c => c.Values.Contains(value)).ToList())
        {
            chip.Drop(value);
        }
        if (state == FacetState.Off)
        {
            return;
        }
        var negated = state == FacetState.Exclude;
        if (ChipOf(value.Kind, negated) is { } joined && !(negated && value.Kind.TakesAll))
        {
            joined.Include(value);
        }
        else
        {
            Add(value, negated);
        }
    }

    /// <returns>The kind's chip of rows with any or all of its values, or turned around, of those with none; null without one.</returns>
    public FilterChip? ChipOf(FilterKind kind, bool negated = false) => _chips.FirstOrDefault(c => c.Kind == kind && c.IsNegated == negated);

    /// <returns>How many rows have the value; none for one not on offer.</returns>
    public FacetCount CountOf(FilterOffer value) => Counts.GetValueOrDefault((value.Kind, value.Key));

    /// <summary>Called when a section opens or closes.</summary>
    internal virtual void SectionToggled()
    {
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var following in _following.Values)
            {
                following.Dispose();
            }
            _changes.Dispose();
        }
    }

    /// <summary>Shows the sections there are now.</summary>
    protected abstract void ShowSections();

    /// <summary>Shows these sections; one is kept while it is among them, so what is typed into it and whether it is open stay.</summary>
    /// <param name="sections">The kind and section of each, in order.</param>
    /// <param name="offers">The values on offer.</param>
    /// <param name="waiting">The kinds whose values are not read yet.</param>
    protected void ShowSections(IEnumerable<(FilterKind Kind, string? Section)> sections, IReadOnlyList<FilterOffer> offers, IReadOnlySet<FilterKind> waiting)
    {
        var kept = _sections.ToDictionary(s => (s.Kind, s.Section));
        List<FacetSection> shown = [.. sections.Select(k => kept.GetValueOrDefault(k) ?? new FacetSection(k.Kind, k.Section, this))];
        // those gone taken out and those new put in place, the rest kept in their order, so a section kept keeps what shows it
        for (var i = _sections.Count - 1; i >= 0; i--)
        {
            if (!shown.Contains(_sections[i]))
            {
                _sections.RemoveAt(i);
            }
        }
        for (var i = 0; i < shown.Count; i++)
        {
            if (i >= _sections.Count || !ReferenceEquals(_sections[i], shown[i]))
            {
                _sections.Insert(i, shown[i]);
            }
        }
        foreach (var section in shown)
        {
            section.Show([.. offers.Where(o => o.Kind == section.Kind && o.Section == section.Section)], waiting.Contains(section.Kind));
        }
        SectionToggled();
    }

    private void ChipsChanged()
    {
        this.RaisePropertyChanged(nameof(HasChips));
        this.RaisePropertyChanged(nameof(ButtonText));
        ShowSections();
        _changes.OnNext(_changes.Value + 1);
    }
}
