// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>
/// The record list's filters: the chips every row shown passes, which are the one record of what filters, and the Filters flyout's sections, each value
/// counted with every other kind's chips applied.
/// </summary>
internal sealed class RecordFilters : ReactiveObject, IDisposable
{
    private readonly IReadOnlyDictionary<FilterKind, IFacet> _facets;
    private readonly FilterLookups _lookups;
    private readonly Action<string> _fail;
    private readonly ObservableCollection<FilterChip> _chips = [];
    private readonly ObservableCollection<FacetSection> _sections = [];
    private readonly Dictionary<FilterChip, IDisposable> _following = [];
    private readonly CompositeDisposable _subscriptions = [];
    // counts the chips' changes
    private readonly BehaviorSubject<int> _changes = new(0);
    private IReadOnlyDictionary<(FilterKind Kind, object Key), int> _counts = new Dictionary<(FilterKind, object), int>();
    // the records listed, whose counts alone are shown

    /// <param name="lookups">What the filters ask of the session.</param>
    /// <param name="slotNames">What the game's biped slots are for.</param>
    /// <param name="slotGroups">The game's slots grouped by the part of the body they cover.</param>
    /// <param name="fail">Says why values could not be read or a filter could not be worked out.</param>
    public RecordFilters(FilterLookups lookups, IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> slotGroups, Action<string> fail)
    {
        (_facets, _lookups, _fail) = (FilterFacets.For(lookups, slotNames, slotGroups, Measured), lookups, fail);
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

    /// <summary>The Filters flyout's sections, a kind each, or a section of one such as a Trait group, for the type listed.</summary>
    public ReadOnlyObservableCollection<FacetSection> Sections { get; }

    /// <summary>What the Filters button says: how many values filter, when any do.</summary>
    public string ButtonText => _chips.Sum(c => c.Values.Count) is > 0 and var active ? Formats.Format(Formats.RecordsFiltersActive, active) : Strings.RecordsFilters;

    /// <summary>Takes every chip off.</summary>
    public ReactiveCommand<Unit, Unit> ClearAll { get; }

    /// <summary>Every value on offer for the type listed, in order of kind.</summary>
    public IReadOnlyList<FilterOffer> Offers
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>
    /// Whether every kind's values are wanted now, as while a filter is typed or saved filters are shown; until they are, the kinds costly to read offer
    /// none, unless a chip filters by them or the open flyout shows one of their sections open.
    /// </summary>
    public bool Wanted
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the Filters flyout is open, so a costly kind's values are read while its section is open.</summary>
    public bool Open
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            SectionToggled();
        }
    }

    /// <summary>Whether the flyout shows a section of a kind costly to read open.</summary>
    internal bool CostlyOpen => Open && _sections.Any(s => s.IsExpanded && IsCostly(s.Kind));

    /// <summary>Called when a section opens or closes.</summary>
    internal void SectionToggled() => this.RaisePropertyChanged(nameof(CostlyOpen));

    /// <summary>What has been read of the values for the records listed.</summary>
    internal FilterReads Reads
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = new(null, new Dictionary<FilterKind, string?>());

    /// <summary>The filter being worked out, while one is.</summary>
    public string? Finding
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>How many of the records a filter measuring them has looked at, while one does.</summary>
    public string? Measuring
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the chips have changed since the rows were last tested against them.</summary>
    public bool Preparing
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <returns>A new chip for the value, which every row shown then passes too.</returns>
    public FilterChip Add(FilterOffer value, bool negated = false)
    {
        var chip = new FilterChip(value, negated, Remove);
        _following[chip] = chip.WhenAnyValue(c => c.Values, c => c.IsNegated).Skip(1).Subscribe(_ => ChipsChanged());
        _chips.Add(chip);
        ChipsChanged();
        return chip;
    }

    /// <returns>The chips as a saved filter of that name; a chip for the same meshes is left out, as it names records of this project alone.</returns>
    /// <param name="name">What it is saved as.</param>
    /// <param name="group">Whether records sharing meshes show as one row.</param>
    /// <param name="textures">Whether sharing meshes asks their texture overrides to match too.</param>
    public SavedFilter Snapshot(string name, bool group, bool textures) =>
        new(name, [.. _chips.Select(c => new SavedChip(c.Kind.Id, c.IsNegated, [.. c.Values.Select(v => v.ToSaved())]))], group, textures);

    /// <summary>
    /// Puts the saved filter's chips in place of these. A value not on offer stands in until its kind's values are read, then is the value read or is
    /// marked missing; a chip of a kind the type listed lacks is left out.
    /// </summary>
    public void Apply(SavedFilter filter)
    {
        foreach (var chip in _chips.ToList())
        {
            Remove(chip);
        }
        foreach (var saved in filter.Chips)
        {
            if (FilterKinds.ById(saved.Kind) is not { } kind || saved.Values.Count == 0 || (Reads.Listed is { } listed && !kind.AppliesTo(listed)))
            {
                continue;
            }
            var values = saved.Values.Select(v => Found(kind, v) ?? Made(kind, v) ?? FilterOffer.Placeholder(kind, v, Reads.Kinds.ContainsKey(kind) || !_facets.ContainsKey(kind))).ToList();
            var chip = Add(values[0], saved.Negated);
            foreach (var value in values.Skip(1))
            {
                chip.Include(value);
            }
        }
    }

    // a saved value of a kind made rather than offered
    private FilterOffer? Made(FilterKind kind, SavedValue saved) =>
        kind == FilterKinds.Layer ? FilterOffers.Layer(saved.Key, saved.Name, _lookups)
        : kind == FilterKinds.SameMeshes && Reads.Listed is { } listed ? FilterOffers.SameMeshes(saved, listed, _lookups) : null;

    // a saved value as the values on offer have it
    private FilterOffer? Found(FilterKind kind, SavedValue saved) => Offers.FirstOrDefault(o => o.Kind == kind && o.Saved is null && FilterOffer.KeyText(o.Key) == saved.Key);

    // saved values standing in become the values read, or are marked missing once their kind is read without them
    private void Settle()
    {
        foreach (var chip in _chips.ToList())
        {
            foreach (var value in chip.Values.Where(v => v is { Saved: not null, IsMissing: false }).ToList())
            {
                if (Found(chip.Kind, value.Saved!) is { } found)
                {
                    chip.Replace(value, found);
                }
                else if (Reads.Kinds.ContainsKey(chip.Kind))
                {
                    chip.Replace(value, FilterOffer.Placeholder(chip.Kind, value.Saved!, missing: true));
                }
            }
        }
    }

    /// <summary>Adds a chip for the values the text names as <c>kind:value</c>, once the values of its kind are read.</summary>
    /// <returns>What the text names, or why it names nothing; null for text that is no filter.</returns>
    /// <param name="text">What was typed.</param>
    /// <param name="cancel">Stops waiting, adding nothing.</param>
    /// <remarks>Records listed in place of those it waited on are waited on in turn; when they could not be listed it adds nothing and says nothing.</remarks>
    public async Task<TypedFilter?> AddTypedAsync(string text, CancellationToken cancel)
    {
        if (FilterQuery.KindOf(text) is not { } kind)
        {
            return AddTyped(text);
        }
        var reads = Reads;
        while (reads is { Failure: null, Listed: { } listed } && kind.AppliesTo(listed) && _facets.ContainsKey(kind) && !reads.Kinds.ContainsKey(kind))
        {
            var waited = reads;
            reads = await this.WhenAnyValue(f => f.Reads).Where(r => !ReferenceEquals(r, waited)).FirstAsync().ToTask(cancel).ConfigureAwait(true);
        }
        if ((reads.Failure ?? reads.Kinds.GetValueOrDefault(kind)) is { } failure)
        {
            return new TypedFilter([], false, failure);
        }
        return reads.Listed is null ? null : AddTyped(text);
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

    /// <returns>Whether the chips take the records with the value, those without it, or neither.</returns>
    public FacetState StateOf(FilterOffer value) =>
        _chips.Where(c => c.Values.Contains(value)).Select(c => c.IsNegated ? FacetState.Exclude : FacetState.Include).DefaultIfEmpty(FacetState.Off).First();

    /// <summary>Steps the value from off to taking the records with it, then, for a kind that can be turned around, those without it, then off again.</summary>
    public void Cycle(FilterOffer value) => Set(value, StateOf(value) switch
    {
        FacetState.Off => FacetState.Include,
        FacetState.Include when value.Kind.Negatable => FacetState.Exclude,
        _ => FacetState.Off,
    });

    /// <summary>
    /// Takes the value off every chip, then onto its kind's chip of records with any such value, or of those with none; a kind taking its values together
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
        if (_chips.FirstOrDefault(c => c.Kind == value.Kind && c.IsNegated == negated && !(negated && c.Kind.TakesAll)) is { } joined)
        {
            joined.Include(value);
        }
        else
        {
            Add(value, negated);
        }
    }

    /// <returns>The values on offer for a kind.</returns>
    public IReadOnlyList<FilterOffer> OffersOf(FilterKind kind) => [.. Offers.Where(o => o.Kind == kind)];

    /// <returns>How many listed records have the value, with every other kind's chips applied; 0 for one not on offer.</returns>
    public int CountOf(FilterOffer value) => _counts.GetValueOrDefault((value.Kind, value.Key));

    /// <summary>Takes in the records listed; chips and values of kinds that no longer apply, and a chip for the same meshes, go.</summary>
    public void Show(RecordCatalog? catalog)
    {
        Reads = new(catalog, new Dictionary<FilterKind, string?>());
        foreach (var chip in _chips.Where(c => c.Kind == FilterKinds.SameMeshes || (catalog is not null && !c.Kind.AppliesTo(catalog))).ToList())
        {
            Remove(chip);
        }
        // values of a kind the type does not have go at once; the rest stay until counted again
        Offers = [.. Offers.Where(o => catalog is not null && o.Kind.AppliesTo(catalog))];
        ShowSections();
    }

    /// <param name="any">Whether the editor runs any runtime framework; their chips go when it runs none.</param>
    public void FrameworksRun(bool any)
    {
        foreach (var chip in _chips.Where(c => c.Kind == FilterKinds.Framework && !any).ToList())
        {
            Remove(chip);
        }
    }

    /// <summary>Narrows the list to the records built from the same meshes as the rows, in place of any such chip before.</summary>
    public void NarrowToSameMeshes(IReadOnlyList<RecordRowViewModel> rows)
    {
        if (FilterOffers.SameMeshes(rows, _lookups) is { } offer)
        {
            Narrow(offer);
        }
    }

    /// <summary>Narrows the list to the records the layer's Edits reach, in place of any such chip before.</summary>
    public void NarrowToLayer(string id, string name) => Narrow(FilterOffers.Layer(id, name, _lookups));

    private void Narrow(FilterOffer offer)
    {
        foreach (var chip in _chips.Where(c => c.Kind == offer.Kind).ToList())
        {
            Remove(chip);
        }
        Add(offer);
    }

    /// <returns>
    /// Whether a row passes every chip, worked out again for each scope and each change to the chips; every row passes with no scope. The values on offer and
    /// their counts are worked out apart, so a slow count never holds the list back.
    /// </returns>
    public IObservable<Func<RecordRowViewModel, bool>> Tests(IObservable<FilterScope?> scopes)
    {
        var asked = scopes.CombineLatest(_changes, this.WhenAnyValue(f => f.Wanted, f => f.CostlyOpen, (wanted, open) => wanted || open).DistinctUntilChanged(),
                (scope, _, wanted) => new Ask(scope, [.. _chips.Select(c => new ChipState(c.Kind, c.Values, c.IsNegated, c.Text))], wanted))
            .Replay(1)
            .RefCount();
        // the rows are marked on the UI thread, and reading the facets that read the rows takes long on a large list
        _subscriptions.Add(asked
            .Latest((ask, cancel) => Task.Run(() => Count(ask, cancel), cancel))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a => ShowCounts(a.Request.Scope?.Listed, a.Result, ProblemText.Optional(a.Error))));
        return asked
            .Do(a => (Preparing, Finding) = (true, Unready(a) is { } chip ? Formats.Format(Formats.ChipFinding, chip.Text) : null))
            .Latest<Ask, Prepared>(Prepare)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Select(a =>
            {
                (Preparing, Finding, Measuring) = (false, null, null);
                foreach (var error in a.Result?.Errors ?? [])
                {
                    _fail(error);
                }
                return a.Result?.Test ?? (_ => true);
            });
    }

    public void Dispose()
    {
        foreach (var following in _following.Values)
        {
            following.Dispose();
        }
        _subscriptions.Dispose();
        _changes.Dispose();
    }

    private void ChipsChanged()
    {
        this.RaisePropertyChanged(nameof(HasChips));
        this.RaisePropertyChanged(nameof(ButtonText));
        ShowSections();
        _changes.OnNext(_changes.Value + 1);
    }

    private void Measured(int done, int of) => RxSchedulers.MainThreadScheduler.Schedule(() => Measuring = Preparing ? Formats.Format(Formats.RecordsMeasured, done, of) : null);

    private void ShowCounts(RecordCatalog? listed, Counted? counted, string? error)
    {
        if (error is not null)
        {
            _fail(error);
        }
        // a count of records listed before is late
        if (listed is null || listed != Reads.Listed)
        {
            return;
        }
        if (counted is null)
        {
            Reads = Reads with { Failure = error };
            return;
        }
        foreach (var failed in counted.Errors)
        {
            _fail(failed);
        }
        Offers = counted.Offers;
        _counts = counted.Counts;
        Reads = new(counted.Listed, counted.Read);
        ShowSections();
        Settle();
    }

    // a section is kept while its values are offered or awaited, so what is typed into it and whether it is open stay; a costly kind not read yet
    // shows its section to open, Traits standing for Trait, whose sections are known only once read
    private void ShowSections()
    {
        var kept = _sections.ToDictionary(s => (s.Kind, s.Section));
        HashSet<FilterKind> waiting = Reads.Listed is { } listed
            ? [.. FilterKinds.All.Where(k => k != FilterKinds.Trait && IsCostly(k) && k.AppliesTo(listed) && !Reads.Kinds.ContainsKey(k) && !Offers.Any(o => o.Kind == k))]
            : [];
        List<FacetSection> shown =
        [
            .. Offers.Select(o => (o.Kind, o.Section)).Concat(waiting.Select(k => (Kind: k, Section: (string?)null))).Distinct()
                .OrderBy(k => FilterKinds.All.ToList().IndexOf(k.Kind))
                .Select(k => kept.GetValueOrDefault(k) ?? new FacetSection(k.Kind, k.Section, this)),
        ];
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
            section.Show([.. Offers.Where(o => o.Kind == section.Kind && o.Section == section.Section)], waiting.Contains(section.Kind));
        }
        SectionToggled();
    }

    private bool IsCostly(FilterKind kind) => _facets.TryGetValue(kind, out var facet) && facet.Costly;

    private static ChipState? Unready(Ask ask) =>
        ask.Scope is not { } scope ? null : ask.Chips.FirstOrDefault(c => c.Tests.Any(t => !t.Ready(scope)));

    private static async Task<Prepared> Prepare(Ask ask, CancellationToken cancel)
    {
        if (ask.Scope is not { } scope || ask.Chips.Count == 0)
        {
            return new Prepared(_ => true, []);
        }
        var prepared = await PrepareAll(scope, ask.Chips, cancel).ConfigureAwait(false);
        List<Func<RecordRowViewModel, bool>> tests = [.. prepared.Select(p => p.Test).OfType<Func<RecordRowViewModel, bool>>()];
        return new Prepared(row => tests.All(t => t(row)), [.. prepared.Select(p => p.Error).OfType<string>()]);
    }

    // each chip's, in order; those asked last are handed the rows the others pass
    private static async Task<IReadOnlyList<(Func<RecordRowViewModel, bool>? Test, string? Error)>> PrepareAll(FilterScope scope, IReadOnlyList<ChipState> chips, CancellationToken cancel)
    {
        var prepared = new (Func<RecordRowViewModel, bool>? Test, string? Error)[chips.Count];
        foreach (var last in chips.Select(c => c.OfTheRest).Distinct().Order().ToList())
        {
            List<int> asked = [.. Enumerable.Range(0, chips.Count).Where(i => chips[i].OfTheRest == last)];
            var left = last ? scope with { Rows = [.. scope.Rows.Where(r => prepared.All(p => p.Test?.Invoke(r) != false))] } : scope;
            foreach (var (i, answer) in asked.Zip(await Task.WhenAll(asked.Select(i => Prepare(left, chips[i], cancel))).ConfigureAwait(false)))
            {
                prepared[i] = answer;
            }
        }
        return prepared;
    }

    // a chip that cannot be worked out narrows nothing and says why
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

    // the kinds cheap to read are shown first when costly ones are read too, unless a chip filters by a costly one, which every count waits on
    private async Task<Counted?> Count(Ask ask, CancellationToken cancel)
    {
        if (ask.Scope is not { } scope)
        {
            return null;
        }
        List<FilterKind> kinds =
        [
            .. FilterKinds.All.Where(k => _facets.TryGetValue(k, out var facet) && k.AppliesTo(scope.Listed) && (ask.Wanted || !facet.Costly || ask.Chips.Any(c => c.Kind == k))),
        ];
        List<FilterKind> cheap = [.. kinds.Where(k => !IsCostly(k))];
        if (cheap.Count < kinds.Count && !ask.Chips.Any(c => IsCostly(c.Kind)))
        {
            var first = await Counting(ask, scope, cheap, cancel).ConfigureAwait(false);
            RxSchedulers.MainThreadScheduler.Schedule(() =>
            {
                if (!cancel.IsCancellationRequested)
                {
                    ShowCounts(scope.Listed, first, null);
                }
            });
        }
        return await Counting(ask, scope, kinds, cancel).ConfigureAwait(false);
    }

    private async Task<Counted> Counting(Ask ask, FilterScope scope, IReadOnlyList<FilterKind> kinds, CancellationToken cancel)
    {
        var read = await Task.WhenAll(kinds.Select(k => Read(k, scope))).ConfigureAwait(false);
        var chips = await PrepareAll(scope, ask.Chips, cancel).ConfigureAwait(false);
        Dictionary<FilterKind, Facet> facets = [];
        foreach (var (kind, facet) in kinds.Zip(read).Where(r => r.Second.Facet is not null).Select(r => (r.First, r.Second.Facet!)))
        {
            facets[kind] = facet;
        }
        List<(FilterKind, Func<RecordRowViewModel, bool>)> tests = [.. ask.Chips.Zip(chips).Where(c => c.Second.Test is not null).Select(c => (c.First.Kind, c.Second.Test!))];
        var counts = await Task.Run(() => FacetCounts.Of(scope.Rows, facets, tests), cancel).ConfigureAwait(false);
        return new Counted(
            scope.Listed, kinds.Zip(read).ToDictionary(r => r.First, r => r.Second.Error), [.. kinds.Where(facets.ContainsKey).SelectMany(k => facets[k].Offers)], counts, [.. read.Select(r => r.Error).OfType<string>()]);
    }

    // a facet that cannot be read offers nothing and says why
    [SuppressMessage("Design", "CA1031", Justification = "A lookup can fail in any way; the other kinds are still offered")]
    private async Task<(Facet? Facet, string? Error)> Read(FilterKind kind, FilterScope scope)
    {
        try
        {
            return (await _facets[kind].Read(scope).ConfigureAwait(false), null);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return (null, Formats.Format(Formats.ChipOffersFailed, kind.Name, ProblemText.Of(e)));
        }
    }

    private sealed record Ask(FilterScope? Scope, IReadOnlyList<ChipState> Chips, bool Wanted);

    private sealed record ChipState(FilterKind Kind, IReadOnlyList<FilterOffer> Values, bool Negated, string Text)
    {
        // a kind taking its values together makes one test of them
        public IReadOnlyList<IRowTest> Tests => Kind.Together([.. Values.Select(v => v.Test)]) is { } together ? [together] : [.. Values.Select(v => v.Test)];

        public bool OfTheRest => Tests.Any(t => t.OfTheRest);
    }

    private sealed record Prepared(Func<RecordRowViewModel, bool> Test, IReadOnlyList<string> Errors);

    private sealed record Counted(RecordCatalog Listed, IReadOnlyDictionary<FilterKind, string?> Read, IReadOnlyList<FilterOffer> Offers, IReadOnlyDictionary<(FilterKind Kind, object Key), int> Counts, IReadOnlyList<string> Errors);
}
