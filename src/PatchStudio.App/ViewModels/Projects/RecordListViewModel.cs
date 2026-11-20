// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using DynamicData;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The records of one type, searchable; a project can show several side by side.</summary>
internal sealed class RecordListViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly SourceList<RecordRowViewModel> _rows = new();
    // refilters after changes are marked; refreshing the rows instead would replace them, losing the grid's selection
    private readonly BehaviorSubject<int> _marks = new(0);
    private readonly Subject<ListRequest> _listRequests = new();
    private readonly Subject<Unit> _stackRequests = new();
    private readonly Subject<Unit> _reloads = new();
    private readonly ReadOnlyObservableCollection<RecordRowViewModel> _visibleRows;
    private Func<FormKey, bool> _edited = _ => false;
    private int _lastList;
    // the records to list again since the answer to the last request showed; null for every one
    private HashSet<FormKey>? _relisting;
    // the catalog the rows were listed from; null before any is
    private RecordCatalog? _listed;
    private TraitsTarget _sameMeshesOf = new([]);
    private Func<FormKey, FlagKind> _flags = _ => FlagKind.None;
    private readonly Action<IReadOnlyList<ProjectAction>> _act;
    private readonly Func<Task<IReadOnlyList<OutfitGroup>>> _readOutfits;
    private readonly IReadOnlyDictionary<int, string> _slotNames;
    private static readonly OutfitChoice AnyOutfit = new(null, Strings.RecordsAllOutfits);
    private IDisposable? _outfitChoices;
    private IDisposable? _raceChoices;
    // the rows selected in the list itself, before their stacks are added
    private IReadOnlyList<RecordRowViewModel> _picked = [];
    private readonly Func<RecordKind, IReadOnlyList<RecordSummary>, Task<RaceSupport>> _races;

    /// <param name="read">Reads, or returns the cached, records of a type.</param>
    /// <param name="sameMeshes">The records of a type built from the same meshes as some of them, texture overrides too when asked.</param>
    /// <param name="outfits">The outfits and what they list, read once.</param>
    /// <param name="listed">Records as runtime frameworks and the project leave their names and biped slots; only those something could change.</param>
    /// <param name="slotNames">What the game's biped slots are for.</param>
    /// <param name="slotGroups">The game's slots grouped by the part of the body they cover.</param>
    /// <param name="races">The races records are built for.</param>
    /// <param name="stacks">The records built from the same meshes as another, texture overrides too when asked, a group each, led by the one to show.</param>
    /// <param name="act">Records actions as one undo step.</param>
    /// <param name="changedBy">Those of the records of a type a runtime framework changes.</param>
    public RecordListViewModel(
        Func<RecordKind, Task<RecordCatalog>> read,
        Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlySet<FormKey>>> sameMeshes,
        Func<Task<IReadOnlyList<OutfitGroup>>> outfits,
        Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlyList<IRecordContext>>> listed,
        IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> slotGroups,
        Func<RecordKind, IReadOnlyList<RecordSummary>, Task<RaceSupport>> races,
        Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlyList<IReadOnlyList<FormKey>>>> stacks, Action<IReadOnlyList<ProjectAction>> act,
        Func<RecordKind, IReadOnlyList<RecordSummary>, string, Task<IReadOnlySet<FormKey>>> changedBy)
    {
        _races = races;
        _slotNames = slotNames;
        _act = act;
        KeepTraits = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        NewLocation = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        ApplySuggestions = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        _readOutfits = outfits;
        FlagChoices = [.. Enum.GetValues<FlagKind>().Where(f => f != FlagKind.None).Append(FlagKind.None).Select(f => new FlagChoice(f))];
        var flags = FlagChoices.Select(c => c.WhenAnyValue(x => x.IsChecked)).CombineLatest()
            .Select(_ => (IReadOnlySet<FlagKind>)FlagChoices.Where(c => c.IsChecked).Select(c => c.Flag).ToHashSet());
        _subscriptions.Add(flags.Subscribe(f => FlagSummary = f.Count == 0 ? Strings.RecordsAnyFlag : string.Join(", ", FlagChoices.Where(c => c.IsChecked).Select(c => c.Label))));
        // a failed lookup filters nothing and says why
        var meshes = this.WhenAnyValue(l => l.SameMeshesOnly, l => l.MatchTextures, (on, textures) => (On: on, Textures: textures))
            .Latest(async (m, _) => m.On && _sameMeshesOf.Kind is { } kind ? await sameMeshes(kind, [.. _sameMeshesOf.Rows.Select(r => r.Record)], m.Textures).ConfigureAwait(false) : null)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Do(a => Error = ProblemText.Optional(a.Error) ?? Error)
            .Select(a => a.Result);
        // what a framework changes turns on the project's own changes, so it is looked up again once they are marked
        var changed = Observable.Switch(this.WhenAnyValue(l => l.Framework).Select(f => f?.Framework)
                .Select(f => f is null ? Observable.Return(f) : _marks.Select(_ => f)))
            .Do(f => Finding = f is null ? null : Formats.Format(Formats.RecordsFindingChanges, f))
            .Latest(async (f, _) => f is not null && _listed is { Records.Count: > 0 } listed ? await changedBy(listed.Kind, listed.Records, f).ConfigureAwait(false) : null)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Do(a => (Error, Finding) = (ProblemText.Optional(a.Error) ?? Error, null))
            .Select(a => a.Result);
        SlotChoices = [.. slotNames.OrderBy(n => n.Key).Select(n => new SlotChoice(n.Key, n.Value))];
        SlotGroups = [.. slotGroups.Select(g => new SlotGroupChoice(SlotNames.Group(g.Kind), [.. SlotChoices.Where(c => g.Slots.Contains(c.Slot))]))];
        var uses = SlotChoices.Count == 0
            ? Observable.Return<IList<SlotUse>>([])
            : SlotChoices.Select(c => c.WhenAnyValue(x => x.Use)).CombineLatest();
        _subscriptions.Add(uses.Subscribe(_ => SlotSummary = SlotChoices.All(c => c.Use == SlotUse.Any)
            ? Strings.RecordsAnySlot
            : string.Join(" ", SlotChoices.Where(c => c.Use != SlotUse.Any).Select(c => c.Mark + c.Slot))));
        _subscriptions.Add(this.WhenAnyValue(l => l.Kind, l => l.Plugin, l => l.Outfit, l => l.Race, l => l.FlagSummary, l => l.SlotSummary, l => l.ChangedOnly, l => l.Framework)
            .Subscribe(_ => ActiveFilters = CountFilters()));
        var slotFilter = uses.CombineLatest(this.WhenAnyValue(l => l.Kind),
            (_, kind) => (Include: Used(SlotUse.Include, kind), Exclude: Used(SlotUse.Exclude, kind)));
        var filters = this.WhenAnyValue(l => l.Search).Throttle(TimeSpan.FromMilliseconds(250))
            .CombineLatest(this.WhenAnyValue(l => l.ChangedOnly), this.WhenAnyValue(l => l.Plugin), this.WhenAnyValue(l => l.Outfit), meshes, flags, slotFilter,
                this.WhenAnyValue(l => l.Race), this.WhenAnyValue(l => l.LackingRace), _marks, changed,
                (search, changedOnly, plugin, outfit, meshes, flags, slots, race, lacking, _, changedBy) =>
                    (Func<RecordRowViewModel, bool>)new RecordFilter(search, changedOnly, plugin?.Plugin, outfit?.Outfit, meshes, flags, slots.Include, slots.Exclude, race?.Race, lacking, changedBy).Shows);
        _subscriptions.Add(_rows.Connect()
            .Filter(filters)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Bind(out _visibleRows)
            .Subscribe(_ => Summary = Formats.Format(Formats.RecordsSummary, _visibleRows.Count)));
        var loads = this.WhenAnyValue(l => l.Kind)
            .Merge(_reloads.Select(_ => Kind))
            .Where(k => k is not null)
            .Do(k => (Reading, Error, Unreadable) = (Formats.Format(Formats.Reading, k!.Name), null, null))
            .Latest((k, _) => read(k!));
        _subscriptions.Add(loads
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a => Show(a.Result, ProblemText.Optional(a.Error))));
        _subscriptions.Add(this.WhenAnyValue(l => l.StackSameMeshes, l => l.MatchTextures).Skip(1).Subscribe(_ => _stackRequests.OnNext(Unit.Default)));
        _subscriptions.Add(_stackRequests.Latest((_, _) => StacksOf(stacks))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a =>
            {
                Error = ProblemText.Optional(a.Error) ?? Error;
                Stack(a.Result ?? []);
            }));
        _subscriptions.Add(_listRequests.Latest((request, _) => ListedOf(listed, request.Records))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a => ShowListed(a.Request, a.Result, ProblemText.Optional(a.Error))));
    }

    /// <summary>The types to choose from; none until <see cref="Offer"/>.</summary>
    public IReadOnlyList<RecordKind> Kinds
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The first of <see cref="Kinds"/> after those patches often change, which a divider sets apart; null when there is none.</summary>
    public RecordKind? FirstUncommon
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <param name="kinds">The types to choose from, those patches often change first.</param>
    public void Offer(IReadOnlyList<RecordKind> kinds)
    {
        Kinds = kinds;
        FirstUncommon = kinds.Any(k => k.Common) ? kinds.FirstOrDefault(k => !k.Common) : null;
    }

    public RecordKind? Kind
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(ShowsOutfits));
            this.RaisePropertyChanged(nameof(ShowsSlots));
            this.RaisePropertyChanged(nameof(ShowsTypes));
            this.RaisePropertyChanged(nameof(ShowsRaces));
            this.RaisePropertyChanged(nameof(ShowsCells));
        }
    }

    /// <summary>Whether the records are cells, which a new location can be made for.</summary>
    public bool ShowsCells => Kind?.Name == "Cell";

    /// <summary>Reads the shown type's records again, as when the project creates or takes away records.</summary>
    /// <remarks>The rows are replaced, so the selection is lost.</remarks>
    public void Reload() => _reloads.OnNext(Unit.Default);

    /// <summary>Whether the type's records are built for races.</summary>
    public bool ShowsRaces => Kind?.Raced ?? false;

    /// <summary>Every race some listed record is built for, after a choice of every record.</summary>
    public IReadOnlyList<RaceChoice> Races
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The race narrowed to; every record when null or its choice has none.</summary>
    public RaceChoice? Race
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Show the records not built for <see cref="Race"/> instead.</summary>
    public bool LackingRace
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the type's records have a type of their own, such as heavy armor or a bow.</summary>
    public bool ShowsTypes => Kind?.Typed ?? false;

    /// <summary>Whether the type's records carry biped slots.</summary>
    public bool ShowsSlots => Kind?.Slotted ?? false;

    /// <summary>Whether the outfit filter applies: outfits list armor.</summary>
    public bool ShowsOutfits => Kind?.Name == "Armor";

    /// <summary>What is being read, while it is.</summary>
    public string? Status => Reading ?? Finding;

    // the records being read, while they are
    private string? Reading
    {
        get;
        set
        {
            field = value;
            this.RaisePropertyChanged(nameof(Status));
        }
    }

    // the framework whose changes are being looked up, while they are
    private string? Finding
    {
        get;
        set
        {
            field = value;
            this.RaisePropertyChanged(nameof(Status));
        }
    }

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
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Every selected row, with the records stacked under any of them; <see cref="Selected"/> is the one focused.</summary>
    public IReadOnlyList<RecordRowViewModel> SelectedRows
    {
        get;
        set
        {
            _picked = value;
            this.RaiseAndSetIfChanged(ref field, WithStacks(value));
        }
    } = [];

    /// <summary>Only records built from the same meshes as the selection when this was turned on.</summary>
    public bool SameMeshesOnly
    {
        get;
        set
        {
            if (value != field)
            {
                _sameMeshesOf = new(value ? SelectedRows : []);
                SameMeshesAs = !value ? null : SelectedRows switch
                {
                    [] => null,
                    [var one] => Formats.Format(Formats.RecordsSameMeshesAs, one.Name.Length > 0 ? one.Name : one.EditorId),
                    [var first, ..] => Formats.Format(Formats.RecordsSameMeshesAsMany, first.Name.Length > 0 ? first.Name : first.EditorId, SelectedRows.Count - 1),
                };
            }
            this.RaiseAndSetIfChanged(ref field, value);
        }
    }

    /// <summary>What <see cref="SameMeshesOnly"/> narrows to, such as "Same meshes as Steel Cuirass"; null while off.</summary>
    public string? SameMeshesAs
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>How many of the list's filters narrow it, besides the search and <see cref="SameMeshesOnly"/>.</summary>
    public int ActiveFilters
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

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

    /// <summary>Only records the project changes.</summary>
    public bool ChangedOnly
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The plugins whose records are listed, each with its count, and every plugin.</summary>
    public IReadOnlyList<PluginChoice> Plugins
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Every outfit that holds some of the listed records, after a choice of every record.</summary>
    public IReadOnlyList<OutfitChoice> Outfits
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The outfit narrowed to; every record when null or its choice has none.</summary>
    public OutfitChoice? Outfit
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The runtime frameworks to narrow to the records of that each changes, after a choice of no narrowing; none to offer when empty.</summary>
    public IReadOnlyList<FrameworkChoice> Frameworks
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasFrameworks));
        }
    } = [];

    public bool HasFrameworks => Frameworks.Count > 0;

    /// <summary>The framework narrowed to; every record when null or its choice has none.</summary>
    public FrameworkChoice? Framework
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <param name="frameworks">The runtime frameworks the editor runs; none when it reads plugins only.</param>
    public void OfferFrameworks(IReadOnlyList<string> frameworks)
    {
        Frameworks = frameworks.Count == 0 ? [] : [new FrameworkChoice(null, Strings.RecordsAnyFramework), .. frameworks.Select(f => new FrameworkChoice(f, f))];
        Framework = Frameworks.Count > 0 ? Frameworks[0] : null;
    }

    /// <summary>The plugin narrowed to; every plugin when null or its choice has none.</summary>
    public PluginChoice? Plugin
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The biped slots the list is narrowed by: a record shows with any slot included and none excluded.</summary>
    public IReadOnlyList<SlotChoice> SlotChoices { get; }

    /// <summary>Groups of <see cref="SlotChoices"/> to include or exclude together.</summary>
    public IReadOnlyList<SlotGroupChoice> SlotGroups { get; }

    /// <summary>The slots included and excluded, or that any will do.</summary>
    public string SlotSummary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = Strings.RecordsAnySlot;

    /// <summary>Stops narrowing the list by slots.</summary>
    public void ClearSlots()
    {
        foreach (var choice in SlotChoices)
        {
            choice.Use = SlotUse.Any;
        }
    }

    /// <summary>The flags the list is narrowed to; every record when none is checked.</summary>
    public IReadOnlyList<FlagChoice> FlagChoices { get; }

    /// <summary>The checked flags, or that any will do.</summary>
    public string FlagSummary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = Strings.RecordsAnyFlag;

    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Summary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public ReadOnlyObservableCollection<RecordRowViewModel> Rows => _visibleRows;

    /// <returns>The selection when the row is in it, else the row and the records stacked under it.</returns>
    /// <param name="row">The row a menu was opened on.</param>
    public IReadOnlyList<RecordRowViewModel> ActedOn(RecordRowViewModel? row) =>
        row is null || SelectedRows.Contains(row) ? SelectedRows : WithStacks([row]);

    /// <summary>Asks for the Traits of the rows a row is acted on with, in a tab of their own.</summary>
    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> KeepTraits { get; }

    /// <summary>Asks for a new location for the cells acted on.</summary>
    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> NewLocation { get; }

    /// <summary>Asks for every suggestion to be applied to the rows acted on.</summary>
    public ReactiveCommand<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>> ApplySuggestions { get; }

    /// <returns>A field of each row, a line each in list order; rows without it are left out.</returns>
    public string Lines(IReadOnlyList<RecordRowViewModel> rows, Func<RecordRowViewModel, string?> field)
    {
        var wanted = rows.ToHashSet();
        return string.Join(Environment.NewLine, Rows.SelectMany(r => r.Stacked.Prepend(r)).Where(wanted.Contains).Select(field).Where(v => !string.IsNullOrEmpty(v)));
    }

    /// <returns>The listed rows not selected.</returns>
    public IReadOnlyList<RecordRowViewModel> Unselected()
    {
        var selected = SelectedRows.ToHashSet();
        return [.. Rows.Where(r => !selected.Contains(r))];
    }

    /// <param name="edited">Whether the project changes a record.</param>
    /// <param name="flags">A record's flag.</param>
    public void Mark(Func<FormKey, bool> edited, Func<FormKey, FlagKind> flags)
    {
        (_edited, _flags) = (edited, flags);
        foreach (var row in _rows.Items)
        {
            row.Edited = edited(row.Record.FormKey);
            row.Flag = flags(row.Record.FormKey);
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
            ReadOutfits();
        }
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
        _subscriptions.Dispose();
        _outfitChoices?.Dispose();
        _raceChoices?.Dispose();
        _rows.Dispose();
        _marks.Dispose();
        _listRequests.Dispose();
        _stackRequests.Dispose();
        _reloads.Dispose();
    }

    private int CountFilters() => new[]
    {
        Plugin?.Plugin is not null,
        ShowsOutfits && Outfit?.Outfit is not null,
        ShowsRaces && Race?.Race is not null,
        FlagChoices.Any(c => c.IsChecked),
        ShowsSlots && SlotChoices.Any(c => c.Use != SlotUse.Any),
        ChangedOnly,
        Framework?.Framework is not null,
    }.Count(on => on);

    // a type without slots is never narrowed by them
    private HashSet<int> Used(SlotUse use, RecordKind? kind) => kind?.Slotted ?? false ? [.. SlotChoices.Where(c => c.Use == use).Select(c => c.Slot)] : [];

    // stacking off folds nothing
    private Task<IReadOnlyList<IReadOnlyList<FormKey>>> StacksOf(
        Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlyList<IReadOnlyList<FormKey>>>> stacks) =>
        !StackSameMeshes || _listed is not { Records.Count: > 0 } listed
            ? Task.FromResult<IReadOnlyList<IReadOnlyList<FormKey>>>([])
            : stacks(listed.Kind, listed.Records, MatchTextures);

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
        _marks.OnNext(_marks.Value + 1);
    }

    // the outfits as the project now leaves them, for armor, keeping the one picked
    private void ReadOutfits()
    {
        _outfitChoices?.Dispose();
        if (!ShowsOutfits)
        {
            return;
        }
        var listed = _rows.Items.Select(r => r.Record.FormKey).ToHashSet();
        var picked = Outfit?.Outfit?.Outfit;
        _outfitChoices = Observable.FromAsync(_readOutfits)
            .Select(groups => groups.Select(g => (Group: g, Count: g.Items.Count(listed.Contains))).Where(g => g.Count > 0).ToList())
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(
                groups =>
                {
                    Outfits = [AnyOutfit, .. groups.Select(g => new OutfitChoice(g.Group, Formats.Format(Formats.RecordsPluginChoice, g.Group.Label, g.Count)))];
                    Outfit = Outfits.FirstOrDefault(c => c.Outfit is { } group && group.Outfit == picked) ?? AnyOutfit;
                },
                e => Outfits = [AnyOutfit, new OutfitChoice(null, Formats.Format(Formats.RecordsOutfitsFailed, ProblemText.Of(e)))]);
    }

    // null with nothing listed
    private async Task<IReadOnlyList<IRecordContext>?> ListedOf(
        Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlyList<IRecordContext>>> listed, IReadOnlySet<FormKey>? only) =>
        _listed is not { Records.Count: > 0 } shown
            ? null
            : await listed(shown.Kind, only is null ? shown.Records : [.. shown.Records.Where(r => only.Contains(r.FormKey))]).ConfigureAwait(false);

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
        foreach (var row in _rows.Items.Where(r => request.Records?.Contains(r.Record.FormKey) ?? true))
        {
            // a record left out is as the plugins have it
            var effective = byKey.GetValueOrDefault(row.Record.FormKey);
            row.Name = effective?.Name ?? row.Record.Name ?? "";
            if (effective is not null && row.Kind.Slotted)
            {
                row.BipedSlots = effective.BipedSlots;
            }
        }
        _marks.OnNext(_marks.Value + 1);
    }

    // the records to list again, every one when null
    private sealed record ListRequest(int Number, IReadOnlySet<FormKey>? Records);

    private void ShowRaces(RecordCatalog? catalog)
    {
        var anyRace = new RaceChoice(null, Strings.RecordsAnyRace);
        Races = [anyRace];
        Race = anyRace;
        _raceChoices?.Dispose();
        if (catalog is not { Kind.Raced: true })
        {
            return;
        }
        _raceChoices = Observable.FromAsync(() => _races(catalog.Kind, catalog.Records))
            .Select(support => (support.ByRecord, Choices: support.ByRecord.Values.SelectMany(r => r).GroupBy(r => r)
                .Select(g => (Name: support.Races.GetValueOrDefault(g.Key) is { } race ? LinkChoice.Of(race) : g.Key.ToString(), g.Key, Count: g.Count()))
                .OrderByDescending(r => r.Count)
                .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                .Select(r => new RaceChoice(r.Key, Formats.Format(Formats.RecordsPluginChoice, r.Name, r.Count)))
                .ToList()))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(
                races =>
                {
                    foreach (var row in _rows.Items)
                    {
                        row.Races = races.ByRecord.GetValueOrDefault(row.Record.FormKey);
                    }
                    Races = [anyRace, .. races.Choices];
                    _marks.OnNext(_marks.Value + 1);
                },
                e => Races = [anyRace, new RaceChoice(null, Formats.Format(Formats.RecordsRacesFailed, ProblemText.Of(e)))]);
    }

    private void Show(RecordCatalog? catalog, string? error)
    {
        Reading = null;
        Error = error;
        SelectedRows = [];
        _listed = catalog;
        Unreadable = catalog is { Unreadable.Count: > 0 } ? Formats.Format(Formats.UnreadablePlugins, catalog.Unreadable.Count) : null;
        var all = new PluginChoice(null, Strings.RecordsAllPlugins);
        Plugins =
        [
            all,
            .. (catalog?.Records ?? []).GroupBy(r => r.Origin).OrderBy(g => g.Key.FileName.String, StringComparer.OrdinalIgnoreCase)
                .Select(g => new PluginChoice(g.Key, Formats.Format(Formats.RecordsPluginChoice, g.Key.FileName.String, g.Count()))),
        ];
        Plugin = all;
        Framework = Frameworks.Count > 0 ? Frameworks[0] : null;
        Outfits = [AnyOutfit];
        Outfit = AnyOutfit;
        ShowRaces(catalog);
        SameMeshesOnly = false;
        _rows.Edit(rows =>
        {
            rows.Clear();
            rows.AddRange(catalog?.Records.Select(r => new RecordRowViewModel(catalog.Kind, r, _slotNames) { Edited = _edited(r.FormKey), Flag = _flags(r.FormKey) }) ?? []);
        });
        RefreshListed();
        _stackRequests.OnNext(Unit.Default);
    }
}
