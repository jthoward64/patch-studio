// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>
/// A list's filters: the chips every row shown passes, which are the one record of what filters, and the Filters flyout, each value counted with
/// every other kind's chips applied.
/// </summary>
internal abstract class ChipFilters : ReactiveObject, IDisposable
{
    private readonly ObservableCollection<FilterChip> _chips = [];
    private readonly Dictionary<FilterChip, IDisposable> _following = [];
    private readonly BehaviorSubject<int> _changes = new(0);

    protected ChipFilters()
    {
        Chips = new(_chips);
        Flyout = new(this);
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

    /// <summary>What the Filters flyout shows.</summary>
    public FilterFlyout Flyout { get; }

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
        var chip = new FilterChip(value, negated, this);
        _following[chip] = new CompositeDisposable(
            chip.WhenAnyValue(c => c.Values, c => c.IsNegated, c => c.NeedsAll).Skip(1).Subscribe(_ => ChipsChanged()),
            Flyout.WhenAnyValue(f => f.Sections).Subscribe(_ => chip.Editor.Refresh()));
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

    /// <summary>Has the chip take the value, off any other that did.</summary>
    public void Take(FilterChip chip, FilterOffer value)
    {
        foreach (var other in _chips.Where(c => c != chip && c.Values.Contains(value)).ToList())
        {
            other.Drop(value);
        }
        chip.Include(value);
    }

    /// <returns>The kind's chip of rows with any or all of its values, or turned around, of those with none; null without one.</returns>
    public FilterChip? ChipOf(FilterKind kind, bool negated = false) => _chips.FirstOrDefault(c => c.Kind == kind && c.IsNegated == negated);

    /// <returns>How many rows have the value; none for one not on offer.</returns>
    public FacetCount CountOf(FilterOffer value) => Counts.GetValueOrDefault((value.Kind, value.Key));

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

    /// <summary>Shows what there is now in the flyout.</summary>
    protected abstract void ShowSections();

    private void ChipsChanged()
    {
        this.RaisePropertyChanged(nameof(HasChips));
        this.RaisePropertyChanged(nameof(ButtonText));
        ShowSections();
        _changes.OnNext(_changes.Value + 1);
    }
}
