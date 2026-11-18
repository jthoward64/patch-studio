// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using DynamicData;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The records of one type, searchable; a project can show several side by side.</summary>
internal sealed class RecordListViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly SourceList<RecordRowViewModel> _rows = new();
    // refilters after changes are marked; refreshing the rows instead would replace them, losing the grid's selection
    private readonly BehaviorSubject<int> _marks = new(0);
    private readonly Subject<Unit> _slotRequests = new();
    private readonly Subject<Unit> _stackRequests = new();
    private readonly Subject<Unit> _reloads = new();
    private readonly ReadOnlyObservableCollection<RecordRowViewModel> _visibleRows;
    private Func<FormKey, string?> _changes = _ => null;
    private Func<FormKey, FlagKind> _flags = _ => FlagKind.None;
    private readonly Action<IReadOnlyList<ProjectAction>> _act;
    private readonly Func<Task<IReadOnlyList<OutfitGroup>>> _readOutfits;
    private readonly IReadOnlyDictionary<int, string> _slotNames;
    private Lazy<Task<IReadOnlyList<OutfitGroup>>> _outfits;
    private IDisposable? _outfitChoices;
    private IDisposable? _raceChoices;
    // the rows selected in the list itself, before their stacks are added
    private IReadOnlyList<RecordRowViewModel> _picked = [];
    private readonly Func<RecordKind, IReadOnlyList<RecordSummary>, Task<RaceSupport>> _races;

    /// <param name="read">Reads, or returns the cached, records of a type.</param>
    /// <param name="sameMeshes">The records of a type built from the same meshes as some of them, texture overrides too when asked.</param>
    /// <param name="outfits">The outfits and what they list, read once.</param>
    /// <param name="slots">Records' biped slots as runtime frameworks and the project leave them.</param>
    /// <param name="slotNames">What the game's biped slots are for.</param>
    /// <param name="slotGroups">The game's slots grouped by the part of the body they cover.</param>
    /// <param name="races">The races records are built for.</param>
    /// <param name="stacks">The records built from the same meshes as another, texture overrides too when asked, a group each, led by the one to show.</param>
    /// <param name="act">Records actions as one undo step.</param>
    public RecordListViewModel(
        Func<RecordKind, Task<RecordCatalog>> read,
        Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlySet<FormKey>>> sameMeshes,
        Func<Task<IReadOnlyList<OutfitGroup>>> outfits,
        Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlyDictionary<FormKey, IReadOnlySet<int>?>>> slots,
        IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> slotGroups,
        Func<RecordKind, IReadOnlyList<RecordSummary>, Task<RaceSupport>> races,
        Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlyList<IReadOnlyList<FormKey>>>> stacks, Action<IReadOnlyList<ProjectAction>> act)
    {
        _races = races;
        _slotNames = slotNames;
        _act = act;
        KeepTraits = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        NewLocation = ReactiveCommand.Create<RecordRowViewModel?, IReadOnlyList<RecordRowViewModel>>(ActedOn);
        _readOutfits = outfits;
        FlagChoices = [.. Enum.GetValues<FlagKind>().Where(f => f != FlagKind.None).Append(FlagKind.None).Select(f => new FlagChoice(f))];
        var flags = FlagChoices.Select(c => c.WhenAnyValue(x => x.IsChecked)).CombineLatest()
            .Select(_ => (IReadOnlySet<FlagKind>)FlagChoices.Where(c => c.IsChecked).Select(c => c.Flag).ToHashSet());
        _subscriptions.Add(flags.Subscribe(f => FlagSummary = f.Count == 0 ? Strings.RecordsAnyFlag : string.Join(", ", FlagChoices.Where(c => c.IsChecked).Select(c => c.Label))));
        _outfits = new Lazy<Task<IReadOnlyList<OutfitGroup>>>(outfits);
        var meshes = this.WhenAnyValue(l => l.SameMeshesOnly, l => l.MatchTextures, (on, textures) => (On: on, Textures: textures))
            .Select(m => m.On && Kind is { } kind && SelectedRows.Count > 0
                ? Observable.FromAsync(() => sameMeshes(kind, [.. SelectedRows.Select(r => r.Record)], m.Textures)).Select(s => (IReadOnlySet<FormKey>?)s)
                : Observable.Return<IReadOnlySet<FormKey>?>(null));
        SlotChoices = [.. slotNames.OrderBy(n => n.Key).Select(n => new SlotChoice(n.Key, n.Value))];
        SlotGroups = [.. slotGroups.Select(g => new SlotGroupChoice(g.Name, [.. SlotChoices.Where(c => g.Slots.Contains(c.Slot))]))];
        var uses = SlotChoices.Count == 0
            ? Observable.Return<IList<SlotUse>>([])
            : SlotChoices.Select(c => c.WhenAnyValue(x => x.Use)).CombineLatest();
        _subscriptions.Add(uses.Subscribe(_ => SlotSummary = SlotChoices.All(c => c.Use == SlotUse.Any)
            ? Strings.RecordsAnySlot
            : string.Join(" ", SlotChoices.Where(c => c.Use != SlotUse.Any).Select(c => c.Mark + c.Slot))));
        var slotFilter = uses.CombineLatest(this.WhenAnyValue(l => l.Kind),
            (_, kind) => (Include: Used(SlotUse.Include, kind), Exclude: Used(SlotUse.Exclude, kind)));
        var filters = this.WhenAnyValue(l => l.Search).Throttle(TimeSpan.FromMilliseconds(250))
            .CombineLatest(this.WhenAnyValue(l => l.ChangedOnly), this.WhenAnyValue(l => l.Plugin), this.WhenAnyValue(l => l.Outfit), Observable.Switch(meshes), flags, slotFilter,
                this.WhenAnyValue(l => l.Race), this.WhenAnyValue(l => l.LackingRace), _marks,
                (search, changedOnly, plugin, outfit, meshes, flags, slots, race, lacking, _) => Matching(search, changedOnly, plugin, outfit, meshes, flags, slots.Include, slots.Exclude, race?.Race, lacking));
        _subscriptions.Add(_rows.Connect()
            .Filter(filters)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Bind(out _visibleRows)
            .Subscribe(_ => Summary = Formats.Format(Formats.RecordsSummary, _visibleRows.Count)));
        var loads = this.WhenAnyValue(l => l.Kind)
            .Merge(_reloads.Select(_ => Kind))
            .Where(k => k is not null)
            .Do(k => (Status, Error, Unreadable) = (Formats.Format(Formats.Reading, k!.Name), null, null))
            .Select(k => Observable.FromAsync(() => read(k!))
                .Select(c => (Catalog: (RecordCatalog?)c, Error: (string?)null))
                .Catch((Exception e) => Observable.Return<(RecordCatalog?, string?)>((null, e.Message))));
        _subscriptions.Add(Observable.Switch(loads)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(Show));
        _subscriptions.Add(this.WhenAnyValue(l => l.StackSameMeshes, l => l.MatchTextures).Skip(1).Subscribe(_ => _stackRequests.OnNext(Unit.Default)));
        _subscriptions.Add(Observable.Switch(_stackRequests.Select(_ => StacksOf(stacks)))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(Stack));
        _subscriptions.Add(Observable.Switch(_slotRequests.Select(_ => SlotsOf(slots)))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(ShowSlots));
    }

    /// <summary>The types to choose from; none until <see cref="Offer"/>.</summary>
    public IReadOnlyList<RecordKind> Kinds
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <param name="kinds">The types to choose from.</param>
    /// <param name="initial">The type shown first.</param>
    public void Offer(IReadOnlyList<RecordKind> kinds, RecordKind? initial)
    {
        Kinds = kinds;
        Kind = initial;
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
    public string? Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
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
        set => this.RaiseAndSetIfChanged(ref field, value);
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

    /// <param name="changes">What the project changes on a record; null for nothing.</param>
    /// <param name="flags">A record's flag.</param>
    public void Mark(Func<FormKey, string?> changes, Func<FormKey, FlagKind> flags)
    {
        (_changes, _flags) = (changes, flags);
        foreach (var row in _rows.Items)
        {
            row.Changes = changes(row.Record.FormKey);
            row.Flag = flags(row.Record.FormKey);
        }
        _marks.OnNext(_marks.Value + 1);
    }

    /// <summary>Reads the listed records' biped slots again, after the project or the runtime frameworks' part in it changes.</summary>
    public void RefreshSlots() => _slotRequests.OnNext(Unit.Default);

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
        _slotRequests.Dispose();
        _stackRequests.Dispose();
        _reloads.Dispose();
    }

    // a type without slots is never narrowed by them
    private HashSet<int> Used(SlotUse use, RecordKind? kind) => kind?.Slotted ?? false ? [.. SlotChoices.Where(c => c.Use == use).Select(c => c.Slot)] : [];

    // a stack shows as its lead when any of its records matches
    private static Func<RecordRowViewModel, bool> Matching(
        string search, bool changedOnly, PluginChoice? plugin, OutfitChoice? outfit, IReadOnlySet<FormKey>? meshes, IReadOnlySet<FlagKind> flags,
        HashSet<int> include, HashSet<int> exclude, FormKey? race, bool lacking)
    {
        var matches = RecordMatching(search, changedOnly, plugin, outfit, meshes, flags, include, exclude, race, lacking);
        return row => row.StackedUnder is null && (matches(row) || row.Stacked.Any(matches));
    }

    private static Func<RecordRowViewModel, bool> RecordMatching(
        string search, bool changedOnly, PluginChoice? plugin, OutfitChoice? outfit, IReadOnlySet<FormKey>? meshes, IReadOnlySet<FlagKind> flags,
        HashSet<int> include, HashSet<int> exclude, FormKey? race, bool lacking) => row =>
        (search.Length == 0 || row.Matches(search))
        && (meshes is null || meshes.Contains(row.Record.FormKey))
        && (!changedOnly || row.Changes is not null)
        && (flags.Count == 0 || flags.Contains(row.Flag))
        && (include.Count == 0 || (row.BipedSlots?.Overlaps(include) ?? false))
        && (exclude.Count == 0 || !(row.BipedSlots?.Overlaps(exclude) ?? false))
        && (race is not { } wanted || (row.Races?.Contains(wanted) ?? false) != lacking)
        && (plugin?.Plugin is not { } only || row.Record.Origin == only)
        && (outfit?.Outfit is not { } group || group.Items.Contains(row.Record.FormKey));

    // stacking off folds nothing
    private IObservable<IReadOnlyList<IReadOnlyList<FormKey>>> StacksOf(
        Func<RecordKind, IReadOnlyList<RecordSummary>, bool, Task<IReadOnlyList<IReadOnlyList<FormKey>>>> stacks)
    {
        if (!StackSameMeshes || Kind is not { } kind || _rows.Count == 0)
        {
            return Observable.Return<IReadOnlyList<IReadOnlyList<FormKey>>>([]);
        }
        List<RecordSummary> records = [.. _rows.Items.Select(r => r.Record)];
        var textures = MatchTextures;
        return Observable.FromAsync(() => stacks(kind, records, textures))
            .Catch((Exception e) =>
            {
                Error = e.Message;
                return Observable.Return<IReadOnlyList<IReadOnlyList<FormKey>>>([]);
            });
    }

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

    private IObservable<(IReadOnlyDictionary<FormKey, IReadOnlySet<int>?>? Slots, string? Error)> SlotsOf(
        Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlyDictionary<FormKey, IReadOnlySet<int>?>>> slots)
    {
        if (Kind is not { Slotted: true } kind || _rows.Count == 0)
        {
            return Observable.Empty<(IReadOnlyDictionary<FormKey, IReadOnlySet<int>?>?, string?)>();
        }
        List<RecordSummary> records = [.. _rows.Items.Select(r => r.Record)];
        return Observable.FromAsync(() => slots(kind, records))
            .Select(found => ((IReadOnlyDictionary<FormKey, IReadOnlySet<int>?>?)found, (string?)null))
            .Catch((Exception e) => Observable.Return<(IReadOnlyDictionary<FormKey, IReadOnlySet<int>?>?, string?)>((null, e.Message)));
    }

    private void ShowSlots((IReadOnlyDictionary<FormKey, IReadOnlySet<int>?>? Slots, string? Error) result)
    {
        if (result.Error is not null)
        {
            Error = result.Error;
            return;
        }
        foreach (var row in _rows.Items)
        {
            if (result.Slots!.TryGetValue(row.Record.FormKey, out var slots))
            {
                row.BipedSlots = slots;
            }
        }
        _marks.OnNext(_marks.Value + 1);
    }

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
                .Select(g => (Name: support.Names[g.Key], g.Key, Count: g.Count()))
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
                e => Races = [anyRace, new RaceChoice(null, Formats.Format(Formats.RecordsRacesFailed, e.Message))]);
    }

    private void Show((RecordCatalog? Catalog, string? Error) result)
    {
        Status = null;
        Error = result.Error;
        SelectedRows = [];
        Unreadable = result.Catalog is { Unreadable.Count: > 0 } catalog ? Formats.Format(Formats.UnreadablePlugins, catalog.Unreadable.Count) : null;
        var all = new PluginChoice(null, Strings.RecordsAllPlugins);
        Plugins =
        [
            all,
            .. (result.Catalog?.Records ?? []).GroupBy(r => r.Origin).OrderBy(g => g.Key.FileName.String, StringComparer.OrdinalIgnoreCase)
                .Select(g => new PluginChoice(g.Key, Formats.Format(Formats.RecordsPluginChoice, g.Key.FileName.String, g.Count()))),
        ];
        Plugin = all;
        var anyOutfit = new OutfitChoice(null, Strings.RecordsAllOutfits);
        Outfits = [anyOutfit];
        Outfit = anyOutfit;
        ShowRaces(result.Catalog);
        var listed = (result.Catalog?.Records ?? []).Select(r => r.FormKey).ToHashSet();
        _outfitChoices?.Dispose();
        _outfitChoices = Observable.FromAsync(() => _outfits.Value)
            .Select(groups => groups.Select(g => (Group: g, Count: g.Items.Count(listed.Contains))).Where(g => g.Count > 0).ToList())
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(
                groups => Outfits = [anyOutfit, .. groups.Select(g => new OutfitChoice(g.Group, Formats.Format(Formats.RecordsPluginChoice, g.Group.Label, g.Count)))],
                e =>
                {
                    // the next record type tries again
                    _outfits = new Lazy<Task<IReadOnlyList<OutfitGroup>>>(_readOutfits);
                    Outfits = [anyOutfit, new OutfitChoice(null, Formats.Format(Formats.RecordsOutfitsFailed, e.Message))];
                });
        SameMeshesOnly = false;
        _rows.Edit(rows =>
        {
            rows.Clear();
            rows.AddRange(result.Catalog?.Records.Select(r => new RecordRowViewModel(r, _slotNames) { Changes = _changes(r.FormKey), Flag = _flags(r.FormKey) }) ?? []);
        });
        RefreshSlots();
        _stackRequests.OnNext(Unit.Default);
    }
}
