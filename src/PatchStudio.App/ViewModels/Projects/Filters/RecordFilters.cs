// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>The record list's filter chips, which every row shown passes, and the values on offer to add.</summary>
internal sealed class RecordFilters : ReactiveObject, IDisposable
{
    private readonly FilterLookups _lookups;
    private readonly Action<string> _fail;
    private readonly ObservableCollection<FilterChip> _chips = [];
    private readonly Dictionary<FilterChip, IDisposable> _following = [];
    private readonly Dictionary<FilterKind, IReadOnlyList<FilterOffer>> _offers = [];
    private readonly Dictionary<FilterKind, SerialDisposable> _reads = [];
    // counts the chips' changes
    private readonly BehaviorSubject<int> _changes = new(0);
    private readonly Pick _adding;
    private RecordCatalog? _listed;

    /// <param name="lookups">What the filters ask of the session.</param>
    /// <param name="slotNames">What the game's biped slots are for.</param>
    /// <param name="slotGroups">The game's slots grouped by the part of the body they cover.</param>
    /// <param name="fail">Says why values could not be read or a filter could not be worked out.</param>
    public RecordFilters(FilterLookups lookups, IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> slotGroups, Action<string> fail)
    {
        (_lookups, _fail) = (lookups, fail);
        Chips = new(_chips);
        _adding = new(() => this.RaisePropertyChanged(nameof(Adding)));
        _offers[FilterKinds.Uses] = FilterOffers.Uses(slotNames, slotGroups);
        _offers[FilterKinds.UsesOnly] = FilterOffers.UsesOnly(slotNames, slotGroups);
        _offers[FilterKinds.Flag] = FilterOffers.Flags();
        _offers[FilterKinds.Changed] = FilterOffers.Changed();
    }

    public ReadOnlyObservableCollection<FilterChip> Chips { get; }

    public bool HasChips => _chips.Count > 0;

    /// <summary>Every value on offer for the type listed, in order of kind.</summary>
    public IReadOnlyList<FilterOffer> Offers
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>None once a pick is added as a chip, so the picker shows none again.</summary>
    public FilterOffer? Adding
    {
        get => _adding.Value;
        set
        {
            if (value is not null)
            {
                Add(value);
            }
            _adding.Picked(value);
        }
    }

    /// <summary>The filter being worked out, while one is.</summary>
    public string? Finding
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <returns>A new chip for the value, which every row shown then passes too.</returns>
    public FilterChip Add(FilterOffer value, bool negated = false)
    {
        var chip = new FilterChip(value, negated, OffersOf, Remove);
        _following[chip] = chip.WhenAnyValue(c => c.Values, c => c.IsNegated).Skip(1).Subscribe(_ => ChipsChanged());
        _chips.Add(chip);
        ChipsChanged();
        return chip;
    }

    /// <summary>Adds a chip for the values the text names as <c>kind:value</c>.</summary>
    /// <returns>What the text names, or why it names nothing; null for text that is no filter.</returns>
    public TypedFilter? AddTyped(string text)
    {
        var typed = FilterQuery.Parse(text, Offers);
        if (typed is { Values.Count: > 0, Problem: null })
        {
            var chip = Add(typed.Values[0], typed.Negated);
            foreach (var value in typed.Values.Skip(1))
            {
                chip.Include(value);
            }
        }
        return typed;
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

    /// <returns>The values on offer for a kind.</returns>
    public IReadOnlyList<FilterOffer> OffersOf(FilterKind kind) => _listed is { } listed && kind.AppliesTo(listed.Kind) ? _offers.GetValueOrDefault(kind) ?? [] : [];

    /// <summary>
    /// Offers the values for the records listed, reading those the session finds but the outfits, which <see cref="ReadOutfits"/> reads; chips of kinds that no
    /// longer apply, and one for the same meshes, go.
    /// </summary>
    public void Show(RecordCatalog? catalog)
    {
        _listed = catalog;
        foreach (var chip in _chips.Where(c => c.Kind == FilterKinds.SameMeshes || (catalog is not null && !c.Kind.AppliesTo(catalog.Kind))).ToList())
        {
            Remove(chip);
        }
        if (catalog is null)
        {
            ShowOffers();
            return;
        }
        _offers[FilterKinds.Plugin] = FilterOffers.Plugins(catalog);
        _offers[FilterKinds.Race] = [];
        _offers[FilterKinds.Outfit] = [];
        _offers[FilterKinds.Keyword] = [];
        _offers[FilterKinds.Traits] = [];
        ShowOffers();
        ReadKeywords();
        Read(FilterKinds.Traits, async () => FilterOffers.Traits(await _lookups.TraitGroups(catalog.Kind, catalog.Records).ConfigureAwait(false), _lookups));
    }

    /// <summary>Reads again what the project's changes can change of the values on offer: the keywords on the records listed.</summary>
    public void ProjectChanged() => ReadKeywords();

    /// <summary>Reads the outfits again as the project now leaves them.</summary>
    public void ReadOutfits()
    {
        if (_listed is { } listed && FilterKinds.Outfit.AppliesTo(listed.Kind))
        {
            Read(FilterKinds.Outfit, async () => FilterOffers.Outfits(await _lookups.Outfits().ConfigureAwait(false), listed, _lookups));
        }
    }

    /// <param name="frameworks">The runtime frameworks the editor runs; none when it reads plugins only, which takes their chips off.</param>
    public void OfferFrameworks(IReadOnlyList<string> frameworks)
    {
        Offer(FilterKinds.Framework, FilterOffers.Frameworks(frameworks, _lookups));
        if (frameworks.Count == 0)
        {
            foreach (var chip in _chips.Where(c => c.Kind == FilterKinds.Framework).ToList())
            {
                Remove(chip);
            }
        }
    }

    public void Offer(FilterKind kind, IReadOnlyList<FilterOffer> offers)
    {
        _offers[kind] = offers;
        ShowOffers();
    }

    /// <summary>Narrows the list to the records built from the same meshes as the rows, in place of any such chip before.</summary>
    public void NarrowToSameMeshes(IReadOnlyList<RecordRowViewModel> rows)
    {
        if (FilterOffers.SameMeshes(rows, _lookups) is { } offer)
        {
            foreach (var chip in _chips.Where(c => c.Kind == FilterKinds.SameMeshes).ToList())
            {
                Remove(chip);
            }
            Add(offer);
        }
    }

    /// <returns>Whether a row passes every chip, worked out again for each scope and each change to the chips; every row passes with no scope.</returns>
    public IObservable<Func<RecordRowViewModel, bool>> Tests(IObservable<FilterScope?> scopes) =>
        scopes.CombineLatest(_changes, (scope, _) => (Scope: scope, Chips: (IReadOnlyList<ChipState>)[.. _chips.Select(c => new ChipState(c.Kind, c.Values, c.IsNegated, c.Text))]))
            .Do(r => Finding = Unready(r.Scope, r.Chips) is { } chip ? Formats.Format(Formats.ChipFinding, chip.Text) : null)
            .Latest((r, cancel) => Prepare(r.Scope, r.Chips, cancel))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Select(a =>
            {
                Finding = null;
                foreach (var error in a.Result?.Errors ?? [])
                {
                    _fail(error);
                }
                return a.Result?.Test ?? (_ => true);
            });

    public void Dispose()
    {
        foreach (var following in _following.Values)
        {
            following.Dispose();
        }
        foreach (var read in _reads.Values)
        {
            read.Dispose();
        }
        _changes.Dispose();
    }

    private void ChipsChanged()
    {
        this.RaisePropertyChanged(nameof(HasChips));
        _changes.OnNext(_changes.Value + 1);
    }

    private void ShowOffers()
    {
        Offers = [.. FilterKinds.All.SelectMany(OffersOf)];
        foreach (var chip in _chips)
        {
            chip.OffersChanged();
        }
    }

    private void ReadKeywords()
    {
        if (_listed is { } listed)
        {
            Read(FilterKinds.Keyword, async () => FilterOffers.Keywords(await _lookups.Keywords(listed.Kind, listed.Records).ConfigureAwait(false), _lookups));
        }
    }

    // a read for the type listed before is dropped
    private void Read(FilterKind kind, Func<Task<IReadOnlyList<FilterOffer>>> read)
    {
        if (!_reads.TryGetValue(kind, out var reading))
        {
            _reads[kind] = reading = new SerialDisposable();
        }
        reading.Disposable = Observable.FromAsync(read)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(offers => Offer(kind, offers), e => _fail(Formats.Format(Formats.ChipOffersFailed, kind.Name, ProblemText.Of(e))));
    }

    private static ChipState? Unready(FilterScope? scope, IReadOnlyList<ChipState> chips) =>
        scope is null ? null : chips.FirstOrDefault(c => c.Tests.Any(t => !t.Ready(scope)));

    private static async Task<Prepared> Prepare(FilterScope? scope, IReadOnlyList<ChipState> chips, CancellationToken cancel)
    {
        if (scope is null || chips.Count == 0)
        {
            return new Prepared(_ => true, []);
        }
        var prepared = await Task.WhenAll(chips.Select(c => Prepare(scope, c, cancel))).ConfigureAwait(false);
        List<Func<RecordRowViewModel, bool>> tests = [.. prepared.Select(p => p.Test).OfType<Func<RecordRowViewModel, bool>>()];
        return new Prepared(row => tests.All(t => t(row)), [.. prepared.Select(p => p.Error).OfType<string>()]);
    }

    // a chip that cannot be worked out narrows nothing and says why
    [SuppressMessage("Design", "CA1031", Justification = "A lookup can fail in any way; the other chips still filter")]
    private static async Task<(Func<RecordRowViewModel, bool>? Test, string? Error)> Prepare(FilterScope scope, ChipState chip, CancellationToken cancel)
    {
        try
        {
            var values = await Task.WhenAll(chip.Tests.Select(t => t.Prepare(scope, cancel))).ConfigureAwait(false);
            return (chip.Negated ? row => !values.Any(v => v(row)) : row => values.Any(v => v(row)), null);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return (null, Formats.Format(Formats.ChipFailed, chip.Text, ProblemText.Of(e)));
        }
    }

    private sealed record ChipState(FilterKind Kind, IReadOnlyList<FilterOffer> Values, bool Negated, string Text)
    {
        // a kind taking its values together makes one test of them
        public IReadOnlyList<IRowTest> Tests => Kind.Together([.. Values.Select(v => v.Test)]) is { } together ? [together] : [.. Values.Select(v => v.Test)];
    }

    private sealed record Prepared(Func<RecordRowViewModel, bool> Test, IReadOnlyList<string> Errors);
}
