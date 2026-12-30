// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Avalonia.Threading;
using DynamicData;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The records of one type, searchable; a project can show several side by side.</summary>
internal sealed class RecordListViewModel : ReactiveObject, IWorkspaceList, IRowList<RecordRowViewModel>, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly SourceList<RecordRowViewModel> _rows = new();
    // refilters after changes are marked; refreshing the rows instead would replace them, losing the grid's selection
    private readonly BehaviorSubject<int> _marks = new(0);
    private readonly KeptRows _kept = new();
    private readonly BehaviorSubject<Unit> _letGo = new(Unit.Default);
    // the rows as filters last read them, the same list until a row or what a filter reads of one changes, so what is read of them is kept
    private IReadOnlyList<RecordRowViewModel>? _marked;
    // the outfit changes the filters last read the rows with
    private long _scopedOutfits;
    private readonly Subject<ListRequest> _listRequests = new();
    private readonly Subject<Unit> _stackRequests = new();
    private readonly Subject<Unit> _reloads = new();
    // how many times the stacks have been asked for
    private int _stacksAsked;
    // a record to scroll to once listed and filtered
    private FormKey? _scrolling;
    // counts the project's changes, and those that may change outfits, which filters turn on
    private long _changes;
    private long _outfitChanges;
    private readonly ReadOnlyObservableCollection<RecordRowViewModel> _visibleRows;
    private Func<FormKey, bool> _edited = _ => false;
    private int _lastList;
    // the records to list again since the answer to the last request showed; null for every one
    private HashSet<FormKey>? _relisting;
    // the catalog the rows were listed from; null before any is
    private RecordCatalog? _listed;
    private Func<FormKey, FlagKind> _flags = _ => FlagKind.None;
    private readonly Action<IReadOnlyList<ProjectAction>> _act;
    private readonly IReadOnlyDictionary<int, string> _slotNames;
    // a filter typed into the search waiting for its kind's values, while one is
    private CancellationTokenSource? _submitting;
    // the rows selected in the list itself, before their stacks are added
    private IReadOnlyList<RecordRowViewModel> _picked = [];
    // ends once the records are listed from the modlist read again
    private TaskCompletionSource? _moving;
    // a record to select once listed
    private (RecordKind Kind, FormKey Record)? _revealing;
    // records to select once every type is listed
    private IReadOnlySet<FormKey>? _choosing;

    /// <param name="read">Reads, or returns the cached, records of a type.</param>
    /// <param name="listed">Records as runtime frameworks and the project leave their names and biped slots; only those something could change.</param>
    /// <param name="slotNames">What the game's biped slots are for.</param>
    /// <param name="slotGroups">The game's slots grouped by the part of the body they cover.</param>
    /// <param name="stacks">The records built from the same meshes as another, texture overrides too when asked, a group each, led by the one to show.</param>
    /// <param name="act">Records actions as one undo step.</param>
    /// <param name="lookups">What the filters ask of the session.</param>
    /// <param name="changeable">Whether the project can be changed, as it says each time that changes.</param>
    /// <param name="saved">The filters saved by name, for every project.</param>
    public RecordListViewModel(
        Func<RecordKind, Task<RecordCatalog>> read,
        Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlyList<IRecordContext>>> listed,
        IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> slotGroups,
        Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlyList<IReadOnlyList<FormKey>>>> stacks, Action<IReadOnlyList<ProjectAction>> act,
        FilterLookups lookups, IObservable<bool> changeable, SavedFilters saved)
    {
        _slotNames = slotNames;
        _act = act;
        KeepTraits = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        NewLocation = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        CreateOutfits = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        AddToLootLists = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        _subscriptions.Add(changeable.Subscribe(c => Changeable = c));
        NewRecord = ReactiveCommand.Create(() => Kind!, this.WhenAnyValue(l => l.Kind, l => l.Changeable, (k, c) => c && k is not null && CreatableKinds.Names.Contains(k.Name)));
        RunRecipes = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        ClearEdits = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        DeleteRecords = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        ReplaceLinks = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        ReplaceEverywhere = ReactiveCommand.Create<RecordRowViewModel?, RecordRowViewModel?>(row => row);
        Compare = ReactiveCommand.Create<RecordRowViewModel?, RecordRowViewModel?>(row => row ?? Selected);
        Filters = new RecordFilters(lookups, slotNames, slotGroups, error => Error = error);
        ClearNarrowing = ReactiveCommand.Create(() =>
        {
            Search = "";
            Filters.ClearAll.Run();
        });
        _subscriptions.Add(Filters);
        Saved = new SavedFiltersViewModel(saved, Filters, this);
        _subscriptions.Add(Saved);
        Filters.Flyout.Saved = Saved;
        Suggestions = new FilterSuggestions(Filters, () => Search = "");
        _subscriptions.Add(Suggestions);
        _subscriptions.Add(this.WhenAnyValue(l => l.Search).Subscribe(search => Suggestions.Text = search));
        _subscriptions.Add(this.WhenAnyValue(l => l.Search, l => l.Suggestions.Asking, (search, asking) => asking || FilterQuery.Prefixed(search)).Subscribe(wanted => Filters.Wanted = wanted));
        _subscriptions.Add(this.WhenAnyValue(l => l.FiltersOpen).Subscribe(open => Filters.Open = open));
        _subscriptions.Add(Filters.WhenAnyValue(f => f.Finding).Subscribe(_ =>
        {
            this.RaisePropertyChanged(nameof(Refiltering));
            this.RaisePropertyChanged(nameof(Working));
        }));
        _subscriptions.Add(Filters.WhenAnyValue(f => f.Measuring).Subscribe(_ => this.RaisePropertyChanged(nameof(Counted))));
        // a filter being typed is no search; only typing waits for a pause
        var searches = this.WhenAnyValue(l => l.Search).Select(s => FilterQuery.Prefixed(s) ? "" : s);
        // before the filters are tested, which the rows kept are read in
        _subscriptions.Add(Filters.Changes.Skip(1).Select(_ => Unit.Default).Merge(searches.DistinctUntilChanged().Skip(1).Select(_ => Unit.Default)).Subscribe(_ => _kept.Keep([])));
        // the rows are filtered again whenever something a filter reads of them is marked
        var scopes = _marks.CombineLatest(this.WhenAnyValue(l => l.MatchTextures), (_, textures) => _listed is { } shown ? new FilterScope(shown, _changes, _scopedOutfits = _outfitChanges, textures, _marked ??= [.. _rows.Items]) : null);
        var filters = searches.Take(1).Concat(searches.Skip(1).Throttle(TimeSpan.FromMilliseconds(250)))
            .CombineLatest(Filters.Tests(scopes), _letGo, (search, chips, _) => new RecordFilter(search, chips, _kept.Has))
            .Replay(1)
            .RefCount();
        _subscriptions.Add(_rows.Connect()
            .Filter(filters.Select(f => (Func<RecordRowViewModel, bool>)f.Shows))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Bind(out _visibleRows)
            .Subscribe(_ =>
            {
                Summary = Formats.Format(Formats.RecordsSummary, _visibleRows.Count);
                MarkPossible();
                ScrollListed();
                RaiseEmpty();
            }));
        // after the rows are filtered, as a filter that lists the same rows changes none
        _subscriptions.Add(filters.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ =>
        {
            MarkPossible();
            RaiseEmpty();
        }));
        _subscriptions.Add(Filters.WhenAnyValue(f => f.Preparing).Subscribe(_ => RaiseEmpty()));
        var loads = this.WhenAnyValue(l => l.Kind)
            .Merge(_reloads.Select(_ => Kind))
            .Where(k => k is not null)
            .Do(k => (Reading, Error, Unreadable) = (Formats.Format(Formats.Reading, k!.Name), null, null))
            .Latest((k, _) => read(k!));
        _subscriptions.Add(loads
            .Subscribe(a => Show(a.Result, ProblemText.Optional(a.Error))));
        _subscriptions.Add(this.WhenAnyValue(l => l.StackSameMeshes, l => l.MatchTextures).Skip(1).Subscribe(_ => _stackRequests.OnNext(Unit.Default)));
        _subscriptions.Add(_stackRequests.Select(_ => ++_stacksAsked).Do(_ => Stacking = true)
            .Latest((_, _) => StacksOf(stacks))
            .Subscribe(a =>
            {
                Error = ProblemText.Optional(a.Error) ?? Error;
                Stack(a.Result ?? []);
                Stacking = a.Request != _stacksAsked;
            }));
        _subscriptions.Add(_listRequests.Latest((request, _) => ListedOf(listed, request.Records))
            .Subscribe(a => ShowListed(a.Request, a.Result, ProblemText.Optional(a.Error))));
    }

    private void RaiseEmpty()
    {
        this.RaisePropertyChanged(nameof(NoneListed));
        this.RaisePropertyChanged(nameof(NoneOfKind));
    }

    private void MarkPossible()
    {
        foreach (var row in _visibleRows)
        {
            (row.IsPossible, row.IsKept) = (row.Rolled, row.Unmatched);
        }
    }

    /// <summary>The types to choose from; none until <see cref="Offer"/>.</summary>
    public IReadOnlyList<RecordKind> Kinds
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <param name="kinds">The types to choose from, those patches often change first.</param>
    public void Offer(IReadOnlyList<RecordKind> kinds) => Kinds = kinds;

    public RecordKind? Kind
    {
        get;
        set
        {
            if (value != field)
            {
                (_scrolling, ScrollPending) = (null, null);
            }
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(ShowsSlots));
            this.RaisePropertyChanged(nameof(ShowsTypes));
            this.RaisePropertyChanged(nameof(CanNarrowToSameSet));
            this.RaisePropertyChanged(nameof(ShowsKinds));
            this.RaisePropertyChanged(nameof(ShowsCells));
            this.RaisePropertyChanged(nameof(NewRecordName));
        }
    }

    /// <summary>Whether the records are cells, which a new location can be made for.</summary>
    public bool ShowsCells => Kind?.Name == "Cell";

    /// <summary>Reads the shown type's records again, as when the project creates or takes away records.</summary>
    /// <remarks>The rows are replaced, so the selection is lost.</remarks>
    public void Reload() => _reloads.OnNext(Unit.Default);

    /// <summary>Reads the shown type's records again from the modlist read again, keeping the filters, the records selected and focused and the scroll,
    /// but for records gone; ends once they are listed.</summary>
    public Task MoveAsync()
    {
        if (Kind is null)
        {
            return Task.CompletedTask;
        }
        _moving ??= new TaskCompletionSource();
        _reloads.OnNext(Unit.Default);
        return _moving.Task;
    }

    /// <summary>The filter chips every row shown passes, and the values on offer to add.</summary>
    public RecordFilters Filters { get; }

    /// <summary>The filters saved by name, for every project.</summary>
    public SavedFiltersViewModel Saved { get; }

    /// <summary>Whether the type's records have a type of their own, such as heavy armor or a bow.</summary>
    public bool ShowsTypes => Kind?.Typed ?? false;

    /// <summary>Whether the list holds records of every type, each row saying its own.</summary>
    public bool ShowsKinds => Kind?.IsAll ?? false;

    /// <summary>Whether the type's records carry biped slots.</summary>
    public bool ShowsSlots => Kind?.Slotted ?? false;

    /// <summary>The records being read, while they are; the list cannot be used until they are.</summary>
    public string? Status => Reading;

    /// <summary>What the list is filtered by again, while the rows from before stay shown.</summary>
    public string? Refiltering => Filters.Finding;

    /// <summary>Whether a typed filter is resolving or the list is filtered again, which goes on while the list is used.</summary>
    public bool Working => Resolving || Refiltering is not null;

    // the records being read, while they are
    private string? Reading
    {
        get;
        set
        {
            field = value;
            this.RaisePropertyChanged(nameof(Status));
            RaiseEmpty();
        }
    }

    /// <summary>Whether the type has records but the search and filters leave none of them.</summary>
    public bool NoneListed => Settled && _rows.Count > 0 && _visibleRows.Count == 0;

    /// <summary>Whether the modlist has no record of the type.</summary>
    public bool NoneOfKind => Settled && _rows.Count == 0;

    // whether the rows are what the type, search and filters leave
    private bool Settled => Reading is null && _listed is not null && !Filters.Preparing;

    /// <summary>Clears the search and the filters.</summary>
    public ReactiveCommand<Unit, Unit> ClearNarrowing { get; }

    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Unreadable
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public RecordRowViewModel? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(CanNarrowToSameSet));
        }
    }

    public int StaysOn { get; set; }

    /// <summary>Every selected row, with the records stacked under any of them; <see cref="Selected"/> is the one focused.</summary>
    public IReadOnlyList<RecordRowViewModel> SelectedRows
    {
        get;
        set
        {
            _picked = value;
            this.RaiseAndSetIfChanged(ref field, WithStacks(value));
            if (_kept.Any)
            {
                // not while the grid is still changing its selection
                Dispatcher.UIThread.Post(LetGo);
            }
        }
    } = [];

    /// <summary>Keeps the rows selected listed through changes about to be made to them, each until it is deselected or flagged or the filters change.</summary>
    public void KeepSelected() => _kept.Keep(_picked.Intersect(_visibleRows));

    private void LetGo()
    {
        if (_kept.Narrow(_picked.ToHashSet().Contains) && !_subscriptions.IsDisposed)
        {
            _letGo.OnNext(Unit.Default);
        }
    }

    /// <summary>Whether the records sharing meshes are being worked out for the records listed.</summary>
    public bool Stacking
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>How the grid sorts the rows; null for the order read. Kept by the view.</summary>
    public ColumnSort? Sort
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The record at the top of the grid as scrolled. Kept by the view.</summary>
    public FormKey? Top
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The row to scroll to the top of the grid, once it shows among the rows as filtered; null for none. The view clears it with <see cref="Scrolled"/>.</summary>
    public RecordRowViewModel? ScrollPending
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether a row is still to be scrolled to, so the row at the top is not the one left off at.</summary>
    public bool ScrollWaiting => _scrolling is not null || ScrollPending is not null;

    /// <summary>Says the row pending has been scrolled to.</summary>
    public void Scrolled() => ScrollPending = null;

    /// <summary>Scrolls the record to the top of the grid once it is listed and the filters have narrowed the list, unless another type is listed first.</summary>
    public void ScrollTo(FormKey record)
    {
        (_scrolling, Top) = (record, record);
        ScrollListed();
    }

    /// <returns>The rows of the records, shown or not, in the order read.</returns>
    public IReadOnlyList<RecordRowViewModel> Find(IReadOnlyCollection<FormKey> records)
    {
        var wanted = records.ToHashSet();
        return [.. _rows.Items.Where(r => wanted.Contains(r.Record.FormKey))];
    }

    private void ScrollListed()
    {
        // the rows are scrolled once filtered, as a scroll into the longer list before lands past the end of the shorter one
        if (_scrolling is { } wanted && !Filters.Preparing && _visibleRows.FirstOrDefault(r => r.Record.FormKey == wanted) is { } row)
        {
            _scrolling = null;
            ScrollPending = row;
        }
    }

    /// <summary>Narrows the list to the records built from the same meshes as the selection, as it is now.</summary>
    public void NarrowToSameMeshes() => Filters.NarrowToSameMeshes(SelectedRows);

    /// <summary>Whether the selection is armors, whose sets can be shown.</summary>
    public bool CanNarrowToSameSet => Kind?.Name == "Armor" && Selected is not null;

    /// <summary>Narrows the list to the armors of the selection's sets, as it is now.</summary>
    public Task NarrowToSameSetAsync() => Filters.NarrowToSameSetAsync(SelectedRows);

    /// <summary>Records built from the same meshes show as one row, led by the one whose plugin loads first.</summary>
    public bool StackSameMeshes
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Records count as built from the same meshes only when their texture overrides match too.</summary>
    public bool MatchTextures
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <param name="frameworks">The runtime frameworks the editor runs; none when it reads plugins only.</param>
    public void OfferFrameworks(IReadOnlyList<string> frameworks) => Filters.FrameworksRun(frameworks.Count > 0);

    public string Search
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            TypedProblem = null;
            // a newer keystroke stops a filter typed before waiting for its values
            _submitting?.Cancel();
        }
    } = "";

    /// <summary>The filters suggested for the search being typed.</summary>
    public FilterSuggestions Suggestions { get; }

    /// <summary>Whether a filter typed into the search waits for the values of its kind to be read.</summary>
    public bool Resolving
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Working));
        }
    }

    /// <summary>Whether the Filters flyout is open.</summary>
    public bool FiltersOpen
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why the filter typed into the search adds no chip; null when there is none.</summary>
    public string? TypedProblem
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Turns a search typed as <c>kind:value</c> into a chip, clearing the search, or says why it cannot; any other search is left as it is.</summary>
    /// <remarks>A filter whose kind's values are still being read waits for them, unless the search changes first.</remarks>
    public async Task SubmitSearch()
    {
        if (_submitting is { } older)
        {
            await older.CancelAsync().ConfigureAwait(true);
        }
        var submitting = _submitting = new CancellationTokenSource();
        try
        {
            var adding = Filters.AddTypedAsync(Search, submitting.Token);
            Resolving = !adding.IsCompleted;
            var typed = await adding.ConfigureAwait(true);
            if (typed?.Problem is { } problem)
            {
                TypedProblem = problem;
            }
            else if (typed is not null)
            {
                Search = "";
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (_submitting == submitting)
            {
                (_submitting, Resolving) = (null, false);
            }
            submitting.Dispose();
        }
    }

    public string Summary
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Counted));
        }
    } = "";

    /// <summary>How many records are listed, or how many a filter has measured while it does.</summary>
    public string Counted => Filters.Measuring ?? Summary;

    public ReadOnlyObservableCollection<RecordRowViewModel> Rows => _visibleRows;

    /// <returns>The selection when the row is in it, else the row and the records stacked under it.</returns>
    /// <param name="row">The row a menu was opened on.</param>
    public IReadOnlyList<RecordRowViewModel> ActedOn(RecordRowViewModel? row) =>
        row is null || SelectedRows.Contains(row) ? SelectedRows : WithStacks([row]);

    /// <summary>Whether the rows acted on are all armors.</summary>
    public bool ActsOnArmors(RecordRowViewModel? row) => new TraitsTarget(ActedOn(row)).Kind is { Name: "Armor" };

    /// <summary>Whether the rows acted on are all items of a type leveled lists hold.</summary>
    public bool ActsOnItems(RecordRowViewModel? row) => new TraitsTarget(ActedOn(row)).Kind is { } kind && Core.Records.Distributables.Listed(kind);

    /// <summary>Whether the rows a row is acted on with are all records the project creates.</summary>
    public bool ActsOnCreated(RecordRowViewModel? row) => ActedOn(row) is { Count: > 0 } rows && rows.All(r => r.Record.FormKey.ModKey == Core.Patching.ProjectRecords.Plugin);

    /// <summary>What clearing the project's edits to records does, as the project stands; null while no project is open.</summary>
    public Func<IReadOnlyList<FormKey>, Core.Patching.ClearedEdits?> Clears { get; init; } = _ => null;

    /// <summary>What Clear Edits does to the rows a row is acted on with; null while no project is open.</summary>
    public Core.Patching.ClearedEdits? Clearing(RecordRowViewModel? row) => Clears([.. ActedOn(row).Select(r => r.Record.FormKey)]);

    /// <summary>Asks for the Traits of the rows a row is acted on with, in a tab of their own.</summary>
    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> KeepTraits { get; }

    /// <summary>Asks for a new record of the type shown, for a type a project can create.</summary>
    public ReactiveCommand<Unit, RecordKind> NewRecord { get; }

    /// <summary>Selects the record after the one selected, in the order the list shows; the view moves the selection by what it gives.</summary>
    public ReactiveCommand<Unit, int> SelectNext { get; } = ReactiveCommand.Create(() => 1);

    /// <summary>Selects the record before the one selected, in the order the list shows.</summary>
    public ReactiveCommand<Unit, int> SelectPrevious { get; } = ReactiveCommand.Create(() => -1);

    /// <summary>Flags the selected records done, then selects the record after them.</summary>
    public ReactiveCommand<Unit, int> DoneAndNext => field ??= ReactiveCommand.Create(() => Done(1));

    /// <summary>Flags the selected records done, then selects the record before them.</summary>
    public ReactiveCommand<Unit, int> DoneAndPrevious => field ??= ReactiveCommand.Create(() => Done(-1));

    /// <summary>What <see cref="NewRecord"/> does, such as "New Outfit…", or why it cannot in a project that cannot be changed; null for no type shown or one a project does not create.</summary>
    public string? NewRecordName => Kind is { } kind && NewRecordText.Of(kind) is { } making
        ? Changeable ? Formats.Format(Formats.RecordsNewRecord, making) : Strings.RecordsNewRecordReadOnly
        : null;

    /// <summary>Whether the project can be changed, as it last said.</summary>
    public bool Changeable
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(NewRecordName));
        }
    }

    /// <summary>Lists every type and selects the records once they are listed.</summary>
    public void Choose(IReadOnlySet<FormKey> records)
    {
        _choosing = records;
        if (Kinds.FirstOrDefault(k => k.IsAll) is { } all && Kind != all)
        {
            Kind = all;
            return;
        }
        RevealListed();
    }

    /// <summary>Lists every type, narrowed to the records the layer's Edits reach.</summary>
    public void FilterToLayer(string id, string name)
    {
        if (Kinds.FirstOrDefault(k => k.IsAll) is { } all && Kind != all)
        {
            Kind = all;
        }
        Filters.NarrowToLayer(id, name);
    }

    /// <summary>Selects the record once it is listed, if the list shows its type.</summary>
    public void Reveal(RecordKind kind, FormKey record)
    {
        _revealing = Kind == kind || Kind?.IsAll == true ? (kind, record) : null;
        RevealListed();
    }

    /// <summary>Asks for the row's versions, or the focused one's, to be set side by side.</summary>
    public ReactiveCommand<RecordRowViewModel?, RecordRowViewModel?> Compare { get; }

    /// <summary>Asks for a new location for the cells acted on.</summary>
    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> NewLocation { get; }

    /// <summary>Asks for outfits proposed from the armors acted on.</summary>
    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> CreateOutfits { get; }

    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> AddToLootLists { get; }

    /// <summary>Asks for Recipes to be run on the rows acted on.</summary>
    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> RunRecipes { get; }

    /// <summary>Asks for the records the project creates among the rows acted on to be taken out of the active layer; gives the rows.</summary>
    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> DeleteRecords { get; }

    /// <summary>Asks for the project's edits to the row's records, or the selection's, to be cleared as <see cref="Clearing"/> says; gives the rows.</summary>
    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> ClearEdits { get; }

    /// <summary>Asks for a form the rows acted on link to be replaced; gives the rows.</summary>
    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> ReplaceLinks { get; }

    /// <summary>Asks for the row's record to be replaced in every record linking to it; gives the row.</summary>
    public ReactiveCommand<RecordRowViewModel?, RecordRowViewModel?> ReplaceEverywhere { get; }

    /// <returns>A field of each row, a line each in list order; rows without it are left out.</returns>
    public string Lines(IReadOnlyList<RecordRowViewModel> rows, Func<RecordRowViewModel, string?> field)
    {
        var wanted = rows.ToHashSet();
        return string.Join(Environment.NewLine, Rows.SelectMany(r => r.Stacked.Prepend(r)).Where(wanted.Contains).Select(field).Where(v => !string.IsNullOrEmpty(v)));
    }

    /// <param name="edited">Whether the project changes a record.</param>
    /// <param name="flags">A record's flag.</param>
    /// <param name="records">The records whose marks may have changed; every one when null.</param>
    public void Mark(Func<FormKey, bool> edited, Func<FormKey, FlagKind> flags, IReadOnlySet<FormKey>? records = null)
    {
        (_edited, _flags) = (edited, flags);
        _changes++;
        if (records is not null && Selected is { } selected && records.Contains(selected.Record.FormKey))
        {
            StaysOn = 0;
        }
        _kept.Narrow(r => r.Flag == flags(r.Record.FormKey));
        foreach (var row in _rows.Items.Where(r => records?.Contains(r.Record.FormKey) ?? true))
        {
            var (now, flag) = (edited(row.Record.FormKey), flags(row.Record.FormKey));
            if (row.Edited != now || row.Flag != flag)
            {
                (row.Edited, row.Flag, _marked) = (now, flag, null);
            }
        }
        _marks.OnNext(_marks.Value + 1);
    }

    /// <summary>Reads listed records' names and biped slots again, after the project or the runtime frameworks' part in it changes.</summary>
    /// <param name="records">The records that may show otherwise; every one when null.</param>
    /// <param name="outfits">Whether the outfits may be otherwise too.</param>
    public void RefreshListed(IReadOnlySet<FormKey>? records = null, bool outfits = true)
    {
        if (records is null)
        {
            _relisting = null;
        }
        else
        {
            _relisting?.UnionWith(records);
        }
        if (_relisting is not { Count: 0 })
        {
            _listRequests.OnNext(new ListRequest(++_lastList, _relisting?.ToHashSet()));
        }
        if (outfits)
        {
            _outfitChanges++;
        }
    }

    /// <summary>Whether every record asked to be listed again has been, and shows it.</summary>
    internal bool ListSettled => _relisting is { Count: 0 };

    private int Done(int by)
    {
        if (SelectedRows.Count > 0)
        {
            StaysOn = 0;
            Flag(FlagKind.Done, SelectedRows);
        }
        return by;
    }

    /// <summary>Flags the rows as one undo step; <see cref="FlagKind.None"/> clears their flags.</summary>
    public void Flag(FlagKind flag, IReadOnlyList<RecordRowViewModel> rows)
    {
        if (rows.Count > 0)
        {
            _act([new SetFlag(flag, [.. rows.Select(r => r.Record.FormKey)])]);
        }
    }
    public void Dispose()
    {
        _submitting?.Cancel();
        _submitting?.Dispose();
        _moving?.TrySetCanceled();
        _subscriptions.Dispose();
        _rows.Dispose();
        _marks.Dispose();
        _letGo.Dispose();
        _listRequests.Dispose();
        _stackRequests.Dispose();
        _reloads.Dispose();
        SelectNext.Dispose();
        SelectPrevious.Dispose();
        DoneAndNext.Dispose();
        DoneAndPrevious.Dispose();
    }

    // stacking off folds nothing
    private async Task<IReadOnlyList<IReadOnlyList<FormKey>>> StacksOf(
        Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlyList<IReadOnlyList<FormKey>>>> stacks) =>
        !StackSameMeshes || _listed is not { Records.Count: > 0 } listed
            ? []
            : [.. (await Task.WhenAll(ByKind(listed, listed.Records).Select(k => stacks(k.Key, [.. k], MatchTextures))).ConfigureAwait(false)).SelectMany(s => s)];

    // a catalog of several types asked of type by type
    private static IEnumerable<IGrouping<RecordKind, RecordSummary>> ByKind(RecordCatalog catalog, IEnumerable<RecordSummary> records) => records.GroupBy(catalog.KindOf);

    private static IReadOnlyList<RecordRowViewModel> WithStacks(IReadOnlyList<RecordRowViewModel> rows) =>
        rows.Any(r => r.Stacked.Count > 0) ? [.. rows.Concat(rows.SelectMany(r => r.Stacked)).Distinct()] : rows;

    private void Stack(IReadOnlyList<IReadOnlyList<FormKey>> stacks)
    {
        var rows = _rows.Items.ToDictionary(r => r.Record.FormKey);
        foreach (var row in rows.Values)
        {
            (row.StackedUnder, row.Stacked) = (null, []);
        }
        foreach (var stack in stacks)
        {
            List<RecordRowViewModel> members = [.. stack.Select(rows.GetValueOrDefault).OfType<RecordRowViewModel>()];
            if (members is [var lead, _, ..])
            {
                lead.Stacked = members[1..];
                foreach (var member in members.Skip(1))
                {
                    member.StackedUnder = lead;
                }
            }
        }
        SelectedRows = [.. _picked.Where(r => r.StackedUnder is null)];
        _marked = null;
        _marks.OnNext(_marks.Value + 1);
    }

    // null with nothing listed
    private async Task<IReadOnlyList<IRecordContext>?> ListedOf(
        Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlyList<IRecordContext>>> listed, IReadOnlySet<FormKey>? only) =>
        _listed is not { Records.Count: > 0 } shown
            ? null
            : await listed(shown.Kind, [.. only is null ? shown.Records : shown.Records.Where(r => only.Contains(r.FormKey))]).ConfigureAwait(false);

    private void ShowListed(ListRequest request, IReadOnlyList<IRecordContext>? found, string? error)
    {
        if (error is not null)
        {
            Error = error;
            return;
        }
        // the last request asked for every record still to list again
        if (request.Number == _lastList)
        {
            _relisting = [];
        }
        if (found is null)
        {
            return;
        }
        var byKey = found.ToDictionary(r => r.FormKey);
        var before = _marked;
        foreach (var row in _rows.Items.Where(r => request.Records?.Contains(r.Record.FormKey) ?? true))
        {
            // a record left out is as the plugins have it
            var effective = byKey.GetValueOrDefault(row.Record.FormKey);
            var name = effective?.Name ?? row.Record.Name ?? "";
            if (row.Name != name)
            {
                (row.Name, _marked) = (name, null);
            }
            if (effective is not null && row.Kind.Slotted && !Same(row.BipedSlots, effective.BipedSlots))
            {
                (row.BipedSlots, _marked) = (effective.BipedSlots, null);
            }
            if (effective is not null && row.Kind.Playable && RecordPlayable.Of(effective.Record) is var playable && row.Playable != playable)
            {
                (row.Playable, _marked) = (playable, null);
            }
        }
        // the filters read nothing else a relist changes
        if (before is null || _marked is null || _outfitChanges != _scopedOutfits)
        {
            _marks.OnNext(_marks.Value + 1);
        }
    }

    private static bool Same(IReadOnlySet<int>? first, IReadOnlySet<int>? second) =>
        ReferenceEquals(first, second) || (first is not null && second is not null && first.SetEquals(second));

    // the records to list again, every one when null
    private sealed record ListRequest(int Number, IReadOnlySet<FormKey>? Records);

    private void Show(RecordCatalog? catalog, string? error)
    {
        var moved = Interlocked.Exchange(ref _moving, null);
        var (selected, focused, top) = moved is null ? (null, null, null) : (_picked.Select(r => r.Record.FormKey).ToHashSet(), Selected?.Record.FormKey, Top);
        var filter = moved is null ? null : Filters.Snapshot("", StackSameMeshes, MatchTextures);
        Reading = null;
        Error = error;
        SelectedRows = [];
        _listed = catalog;
        Unreadable = catalog is { Unreadable.Count: > 0 } ? Formats.Format(Formats.UnreadablePlugins, catalog.Unreadable.Count) : null;
        if (filter is not null)
        {
            Filters.Show(null);
        }
        Filters.Show(catalog);
        if (filter is not null)
        {
            Filters.Apply(filter);
        }
        _marked = null;
        _rows.Edit(rows =>
        {
            rows.Clear();
            rows.AddRange(catalog?.Records.Select(r => new RecordRowViewModel(catalog.KindOf(r), r, _slotNames) { Edited = _edited(r.FormKey), Flag = _flags(r.FormKey) }) ?? []);
        });
        if (selected is not null)
        {
            Selected = focused is { } key ? Find([key]) is [var row, ..] ? row : null : null;
            SelectedRows = Find(selected);
        }
        if (top is { } first && moved is not null)
        {
            ScrollTo(first);
        }
        RaiseEmpty();
        RefreshListed();
        _stackRequests.OnNext(Unit.Default);
        RevealListed();
        moved?.SetResult();
    }

    private void RevealListed()
    {
        if (_choosing is { } chosen && _listed?.Kind.IsAll == true)
        {
            _choosing = null;
            SelectedRows = [.. _rows.Items.Where(r => chosen.Contains(r.Record.FormKey))];
            Selected = SelectedRows.Count > 0 ? SelectedRows[0] : null;
        }
        if (_revealing is { } wanted && (_listed?.Kind == wanted.Kind || _listed?.Kind.IsAll == true) && _rows.Items.FirstOrDefault(r => r.Record.FormKey == wanted.Record) is { } row)
        {
            _revealing = null;
            SelectedRows = [row];
            Selected = row;
        }
    }
}
