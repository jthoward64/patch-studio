// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>
/// The record list's filters: the chips every row shown passes, which are the one record of what filters, and the Filters flyout, each value counted with
/// every other kind's chips applied.
/// </summary>
internal sealed class RecordFilters : ChipFilters
{
    private readonly IReadOnlyDictionary<FilterKind, IFacet> _facets;
    private readonly FilterLookups _lookups;
    private readonly Action<string> _fail;
    // makes facets apart from the list's, so that reading one record does not displace what was read of them all
    private readonly Func<IReadOnlyDictionary<FilterKind, IFacet>> _apart;
    private FilterScope? _scope;
    private readonly CompositeDisposable _subscriptions = [];
    private IReadOnlyList<FilterKind> _kinds = [];

    /// <param name="lookups">What the filters ask of the session.</param>
    /// <param name="slotNames">What the game's biped slots are for.</param>
    /// <param name="slotGroups">The game's slots grouped by the part of the body they cover.</param>
    /// <param name="fail">Says why values could not be read or a filter could not be worked out.</param>
    public RecordFilters(FilterLookups lookups, IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> slotGroups, Action<string> fail)
    {
        (_facets, _lookups, _fail) = (FilterFacets.For(lookups, slotNames, slotGroups, Measured), lookups, fail);
        _apart = () => FilterFacets.For(lookups, slotNames, slotGroups);
        _subscriptions.Add(Flyout.WhenAnyValue(f => f.KindsShown).Subscribe(_ => AskCostly()));
    }

    /// <summary>Every value on offer for the type listed, in order of kind.</summary>
    public IReadOnlyList<FilterOffer> Offers
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>
    /// Whether every kind's values are wanted now, as while a filter is typed; until they are, the kinds costly to read offer none, unless a chip filters by
    /// them or the open flyout has shown them.
    /// </summary>
    public bool Wanted
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the Filters flyout is open, so a costly kind's values are read once they show.</summary>
    public bool Open
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            AskCostly();
        }
    }

    /// <summary>Whether the flyout has shown values costly to read since it opened, or the saved filters, which can name any.</summary>
    internal bool CostlyOpen
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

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

    /// <returns>The chips as a saved filter of that name; a chip for the same meshes is left out, as it names records of this project alone.</returns>
    /// <param name="name">What it is saved as.</param>
    /// <param name="group">Whether records sharing meshes show as one row.</param>
    /// <param name="textures">Whether sharing meshes asks their texture overrides to match too.</param>
    public SavedFilter Snapshot(string name, bool group, bool textures) =>
        new(name, [.. Chips.Select(c => new SavedChip(c.Kind.Id, c.IsNegated, [.. c.Values.Select(v => v.ToSaved())], c.NeedsAll))], group, textures);

    /// <summary>
    /// Puts the saved filter's chips in place of these. A value not on offer stands in until its kind's values are read, then is the value read or is
    /// marked missing; a chip of a kind the type listed lacks is left out.
    /// </summary>
    public void Apply(SavedFilter filter)
    {
        foreach (var chip in Chips.ToList())
        {
            Remove(chip);
        }
        foreach (var saved in filter.Chips)
        {
            if (FilterKinds.ById(saved.Kind) is not { } kind || saved.Values.Count == 0 || (Reads.Listed is { } listed && !kind.AppliesTo(listed)))
            {
                continue;
            }
            var remade = kind == FilterKinds.SameSet && Reads.Listed is not null;
            var values = saved.Values.Select(v => Found(kind, v) ?? Made(kind, v) ?? RecordOffer.Placeholder(kind, v, !remade && (Reads.Kinds.ContainsKey(kind) || !_facets.ContainsKey(kind)))).ToList();
            var chip = Add(values[0], saved.Negated);
            chip.NeedsAll = saved.All;
            foreach (var value in values.Skip(1))
            {
                chip.Include(value);
            }
            if (remade)
            {
                foreach (var value in values)
                {
                    _ = RemakeSameSetAsync(chip, value);
                }
            }
        }
    }

    // a saved value of a kind made rather than offered
    private RecordOffer? Made(FilterKind kind, SavedValue saved) =>
        kind == FilterKinds.Layer ? FilterOffers.Layer(saved.Key, saved.Name, _lookups)
        : kind == FilterKinds.SameMeshes && Reads.Listed is { } listed ? FilterOffers.SameMeshes(saved, listed, _lookups) : null;

    // a saved same-set value stands in until its sets are worked out, then is them, or is marked missing when its armors are not listed
    private async Task RemakeSameSetAsync(FilterChip chip, FilterOffer standing)
    {
        if (standing.Saved is not { } saved || Reads.Listed is not { } listed)
        {
            return;
        }
        try
        {
            chip.Replace(standing, await FilterOffers.SameSetAsync(saved, listed, _lookups).ConfigureAwait(true) ?? RecordOffer.Placeholder(FilterKinds.SameSet, saved, missing: true));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _fail(Formats.Format(Formats.ChipFailed, chip.Text, ProblemText.Of(e)));
            chip.Replace(standing, RecordOffer.Placeholder(FilterKinds.SameSet, saved, missing: true));
        }
    }

    // a saved value as the values on offer have it
    private FilterOffer? Found(FilterKind kind, SavedValue saved) => Offers.FirstOrDefault(o => o.Kind == kind && o.Saved is null && FilterOffer.KeyText(o.Key) == saved.Key);

    // saved values standing in become the values read, or are marked missing once their kind is read without them
    private void Settle()
    {
        foreach (var chip in Chips.ToList())
        {
            foreach (var value in chip.Values.Where(v => v.IsUnread).ToList())
            {
                if (Found(chip.Kind, value.Saved!) is { } found)
                {
                    chip.Replace(value, found);
                }
                else if (Reads.Failure is not null || Reads.Kinds.ContainsKey(chip.Kind))
                {
                    chip.Replace(value, RecordOffer.Placeholder(chip.Kind, value.Saved!, missing: true));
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

    /// <summary>Filters by the values the text names as <c>kind:value</c>, as choosing each of them does.</summary>
    /// <returns>What the text names, or why it names nothing; null for text that is no filter.</returns>
    public TypedFilter? AddTyped(string text)
    {
        var typed = FilterQuery.Parse(text, Offers);
        if (typed is { Values.Count: > 0, Problem: null })
        {
            foreach (var value in typed.Values)
            {
                Set(value, typed.Negated ? FacetState.Exclude : FacetState.Include);
            }
        }
        return typed;
    }

    /// <returns>The values on offer for a kind.</returns>
    public IReadOnlyList<FilterOffer> OffersOf(FilterKind kind) => [.. Offers.Where(o => o.Kind == kind)];

    /// <returns>The kinds a record's own values can be filtered by, those costly to read over many records or the rest.</returns>
    public IReadOnlyList<FilterKind> KindsOf(RecordRowViewModel row, bool costly) => _scope is not { Listed: var listed } ? [] :
    [
        // yes or no is told by the row itself, and the slots alone by the slots
        .. FilterKinds.All.Where(k => _facets.ContainsKey(k) && IsCostly(k) == costly && !k.YesNo && !k.TakesAll && k.AppliesTo(listed.KindOf(row.Record))),
    ];

    /// <returns>The values the record has of the kinds, as the project leaves it now; kinds it has none of left out.</returns>
    public async Task<IReadOnlyList<RowFilterGroup>> ValuesOf(RecordRowViewModel row, IReadOnlyList<FilterKind> kinds)
    {
        if (_scope is not { } scope)
        {
            return [];
        }
        var alone = scope with { Listed = scope.Listed.Only(row.Record), Rows = [row] };
        return await Task.Run(async () =>
        {
            var facets = _apart();
            var read = await Task.WhenAll(kinds.Select(k => facets[k].Read(alone))).ConfigureAwait(false);
            return (IReadOnlyList<RowFilterGroup>)
            [
                .. kinds.Zip(read).SelectMany(r =>
                {
                    var held = r.Second.Of(row.Record.FormKey).ToHashSet();
                    return r.Second.Offers.Where(o => held.Contains(o.Key)).GroupBy(o => o.Section)
                        .Select(g => new RowFilterGroup(r.First.TitleOf(g.Key), [.. g.Cast<RecordOffer>().Select(o => o.With(new FacetTest(_facets[r.First], o.Key)))]));
                }),
            ];
        }).ConfigureAwait(true);
    }

    /// <summary>Takes in the records listed; chips and values of kinds that no longer apply, and chips for the same meshes or sets, go.</summary>
    public void Show(RecordCatalog? catalog)
    {
        Reads = new(catalog, new Dictionary<FilterKind, string?>());
        foreach (var chip in Chips.Where(c => c.Kind == FilterKinds.SameMeshes || c.Kind == FilterKinds.SameSet || (catalog is not null && !c.Kind.AppliesTo(catalog))).ToList())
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
        foreach (var chip in Chips.Where(c => c.Kind == FilterKinds.Framework && !any).ToList())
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

    /// <summary>Narrows the list to the armors of the rows' sets once they are worked out, in place of any such chip before.</summary>
    public async Task NarrowToSameSetAsync(IReadOnlyList<RecordRowViewModel> rows)
    {
        try
        {
            if (await FilterOffers.SameSetAsync(rows, _lookups).ConfigureAwait(true) is { } offer)
            {
                Narrow(offer);
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _fail(Formats.Format(Formats.ChipFailed, Strings.RecordsSameSet, ProblemText.Of(e)));
        }
    }

    /// <summary>Narrows the list to the records the layer's Edits reach, in place of any such chip before.</summary>
    public void NarrowToLayer(string id, string name) => Narrow(FilterOffers.Layer(id, name, _lookups));

    private void Narrow(FilterOffer offer)
    {
        foreach (var chip in Chips.Where(c => c.Kind == offer.Kind).ToList())
        {
            Remove(chip);
        }
        Add(offer);
    }

    /// <returns>
    /// Whether a row passes every chip, null when a roll the game makes decides it, worked out again for each scope and each change to the chips; every row passes with no scope. The values on offer and
    /// their counts are worked out apart, so a slow count never holds the list back.
    /// </returns>
    public IObservable<Func<RecordRowViewModel, bool?>> Tests(IObservable<FilterScope?> scopes)
    {
        var asked = scopes.CombineLatest(Changes, this.WhenAnyValue(f => f.Wanted, f => f.CostlyOpen, (wanted, open) => wanted || open).DistinctUntilChanged(),
                (scope, _, wanted) => new Ask(scope, [.. Chips.Select(c => new ChipState(c.Kind, c.Values, c.IsNegated, c.NeedsAll && !c.IsNegated, c.Text))], wanted))
            .Do(a => _scope = a.Scope)
            .Replay(1)
            .RefCount();
        // the rows are marked on the UI thread, and reading the facets that read the rows takes long on a large list
        _subscriptions.Add(asked
            .Latest((ask, cancel) => Task.Run(() => Count(ask, cancel), cancel))
            .Subscribe(a => ShowCounts(a.Request.Scope?.Listed, a.Result, ProblemText.Optional(a.Error))));
        return asked
            .Do(a => (Preparing, Finding) = (true, Unready(a) is { } chip ? Formats.Format(Formats.ChipFinding, chip.Text) : null))
            .Latest<Ask, Prepared>(Prepare)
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

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _subscriptions.Dispose();
        }
        base.Dispose(disposing);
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
            Settle();
            return;
        }
        var first = Reads.Kinds.Count == 0;
        foreach (var failed in counted.Errors)
        {
            _fail(failed);
        }
        Offers = counted.Offers;
        Counts = counted.Counts;
        Reads = new(counted.Listed, counted.Read);
        ShowSections();
        if (first)
        {
            Flyout.Reorder();
        }
        Settle();
    }

    // while no records are listed the kinds of those before stay
    protected override void ShowSections()
    {
        if (Reads.Listed is { } listed)
        {
            _kinds = [.. FilterKinds.All.Where(k => _facets.ContainsKey(k) && k.AppliesTo(listed))];
        }
        Flyout.Show(_kinds, Offers, _kinds.Where(k => IsCostly(k) && !Reads.Kinds.ContainsKey(k) && !Offers.Any(o => o.Kind == k)).ToHashSet());
    }

    private void AskCostly() => CostlyOpen = Open && (CostlyOpen || Flyout.SavedShown || Flyout.KindsShown.Any(IsCostly));

    /// <summary>Whether a kind's values are read only once wanted.</summary>
    internal bool IsCostly(FilterKind kind) => _facets.TryGetValue(kind, out var facet) && facet.Costly;

    private static ChipState? Unready(Ask ask) =>
        ask.Scope is not { } scope ? null : ask.Chips.FirstOrDefault(c => c.Tests.Any(t => !t.Ready(scope)));

    private static async Task<Prepared> Prepare(Ask ask, CancellationToken cancel)
    {
        if (ask.Scope is not { } scope || ask.Chips.Count == 0)
        {
            return new Prepared(_ => true, []);
        }
        // the rows stay as they are until its value is read or marked missing, either of which asks again
        if (ask.Chips.Any(c => c.Values.Any(v => v.IsUnread)))
        {
            await Task.Delay(Timeout.Infinite, cancel).ConfigureAwait(false);
        }
        var prepared = await PrepareAll(scope, ask.Chips, cancel).ConfigureAwait(false);
        List<Func<RecordRowViewModel, bool?>> tests = [.. prepared.Select(p => p.Test).OfType<Func<RecordRowViewModel, bool?>>()];
        return new Prepared(row => All(tests, row), [.. prepared.Select(p => p.Error).OfType<string>()]);
    }

    // each chip's, in order; those asked last are handed the rows the others pass
    private static async Task<IReadOnlyList<(Func<RecordRowViewModel, bool?>? Test, string? Error)>> PrepareAll(FilterScope scope, IReadOnlyList<ChipState> chips, CancellationToken cancel)
    {
        var prepared = new (Func<RecordRowViewModel, bool?>? Test, string? Error)[chips.Count];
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

    private static bool? All(IReadOnlyList<Func<RecordRowViewModel, bool?>> tests, RecordRowViewModel row)
    {
        bool? all = true;
        foreach (var test in tests)
        {
            all &= test(row);
            if (all == false)
            {
                break;
            }
        }
        return all;
    }

    private static bool? Any(IReadOnlyList<Func<RecordRowViewModel, bool?>> tests, RecordRowViewModel row)
    {
        bool? any = false;
        foreach (var test in tests)
        {
            any |= test(row);
            if (any == true)
            {
                break;
            }
        }
        return any;
    }

    // a chip that cannot be worked out narrows nothing and says why
    private static async Task<(Func<RecordRowViewModel, bool?>? Test, string? Error)> Prepare(FilterScope scope, ChipState chip, CancellationToken cancel)
    {
        try
        {
            var values = await Task.WhenAll(chip.Tests.Select(t => t.Prepare(scope, cancel))).ConfigureAwait(false);
            return (chip.Negated ? row => !Any(values, row) : chip.NeedsAll ? row => All(values, row) : row => Any(values, row), null);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return (null, Formats.Format(Formats.ChipFailed, chip.Text, ProblemText.Of(e)));
        }
    }

    // the kinds cheap to read are shown first when costly ones are still to be read, unless a chip filters by a costly one, which every count waits on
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
        if (kinds.Any(k => IsCostly(k) && !_facets[k].Ready(scope)) && !ask.Chips.Any(c => IsCostly(c.Kind)))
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
        List<(FilterKind, bool, Func<RecordRowViewModel, bool?>)> tests = [.. ask.Chips.Zip(chips).Where(c => c.Second.Test is not null).Select(c => (c.First.Kind, c.First.NeedsAll, c.Second.Test!))];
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

    private sealed record ChipState(FilterKind Kind, IReadOnlyList<FilterOffer> Values, bool Negated, bool NeedsAll, string Text)
    {
        // a kind taking its values together makes one test of them
        public IReadOnlyList<IRowTest> Tests => Kind.Together(Each) is { } together ? [together] : Each;

        private IReadOnlyList<IRowTest> Each => [.. Values.Cast<RecordOffer>().Select(v => v.Test)];

        public bool OfTheRest => Tests.Any(t => t.OfTheRest);
    }

    private sealed record Prepared(Func<RecordRowViewModel, bool?> Test, IReadOnlyList<string> Errors);

    private sealed record Counted(RecordCatalog Listed, IReadOnlyDictionary<FilterKind, string?> Read, IReadOnlyList<FilterOffer> Offers, IReadOnlyDictionary<(FilterKind Kind, object Key), FacetCount> Counts, IReadOnlyList<string> Errors);
}
