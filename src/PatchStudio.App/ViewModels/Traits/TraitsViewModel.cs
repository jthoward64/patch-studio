// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Settings;
using PatchStudio.Core.Facts;
using PatchStudio.Core.Presets;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Traits.Entries;
using PatchStudio.ViewModels.Traits.Layout;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The Traits that apply to the selected records, laid out by their patchers, or listed flat while searching.</summary>
internal sealed class TraitsViewModel : ReactiveObject, IDisposable
{
    private readonly Action<IReadOnlyList<ProjectAction>> _act;
    private readonly PlanOnStates _plan;
    private readonly IconFiles _files;
    private readonly IDisposable _search;
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2213", Justification = "Completed instead, so a view subscribing after disposal gets completion rather than a throw")]
    private readonly System.Reactive.Subjects.Subject<TraitLayoutViewModel> _revealing = new();
    private IDisposable? _unmarking;
    // rows, groups and layouts are reused across selections, so the panel only builds controls for what changes
    private readonly Dictionary<string, TraitRowViewModel> _knownRows = [];
    private readonly Dictionary<string, TraitGroupViewModel> _knownGroups = [];
    private readonly Dictionary<string, TraitLayoutCache> _layouts = [];
    private readonly Dictionary<string, IconViewModel?> _traitIcons = [];
    private readonly Dictionary<string, IconViewModel> _branchIcons = [];
    private readonly Dictionary<string, string> _chosen = [];
    private readonly Folds _folds;
    // the selection's Trait states as last shown, for a preset read off it
    private IReadOnlyDictionary<string, TraitState> _states = new Dictionary<string, TraitState>();
    private OutfitFactMap _facts = new([]);
    private readonly StagedSync<TraitLayoutViewModel> _shownLayouts;
    private IReadOnlyList<TraitRowViewModel> _rows = [];
    private List<FormKey> _records = [];
    // the latest suggestions and the records they are for, shown once those records' Traits are
    private IReadOnlyList<FormKey> _suggested = [];
    private Dictionary<string, SuggestionViewModel> _held = [];

    /// <param name="act">Records project actions as one undo step.</param>
    /// <param name="plan">Records as one undo step the actions worked out from the records' Trait states, by qualified name, as the change finds them.</param>
    /// <param name="files">Reads icons.</param>
    /// <param name="record">The fields set by hand, shown above the Traits.</param>
    /// <param name="entries">An NPC's entries, shown below the Traits.</param>
    /// <param name="distribute">Where the records are given, shown below their fields.</param>
    /// <param name="folds">What is folded away, shared with the project's other Traits panels.</param>
    /// <param name="presets">The user's presets.</param>
    /// <param name="outfit">What the meshes and their shape say of the records shown, for the Outfit view.</param>
    public TraitsViewModel(
        Action<IReadOnlyList<ProjectAction>> act,
        PlanOnStates plan,
        IconFiles files,
        RecordFieldsViewModel record,
        NpcEntriesViewModel entries,
        DistributeViewModel distribute,
        Folds folds,
        UserPresets presets,
        OutfitLookups outfit)
    {
        Outfit = new OutfitViewModel(plan, outfit);
        Presets = new PresetsViewModel(PresetCatalog.Shipped, presets, plan, () => _states, () => _facts, () => Outfit.Writing);
        (_act, _plan, _files, Record, Entries, Distribute, _folds) = (act, plan, files, record, entries, distribute, folds);
        (RecordFold, DistributeFold, EntriesFold) = (folds.Of("#record"), folds.Of("#distribute"), folds.Of("#entries"));
        _shownLayouts = new(Layouts);
        AcceptAll = ReactiveCommand.Create(
            () => act(Acceptable),
            this.WhenAnyValue(t => t.Acceptable, acceptable => acceptable.Count > 0));
        _search = this.WhenAnyValue(t => t.Search).Throttle(TimeSpan.FromMilliseconds(200))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ => Rebuild());
    }

    public RecordFieldsViewModel Record { get; }

    public Fold RecordFold { get; }

    /// <summary>The presets offered for the selected records.</summary>
    public PresetsViewModel Presets { get; }

    /// <summary>The selected records as outfits, asked fact by fact.</summary>
    public OutfitViewModel Outfit { get; }

    public Fold DistributeFold { get; }

    public Fold EntriesFold { get; }

    public NpcEntriesViewModel Entries { get; }

    public DistributeViewModel Distribute { get; }

    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>Whether the search is set, so the panel lists matches flat.</summary>
    public bool Searching
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>How many records are selected; null when none are.</summary>
    public string? Summary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The latest selection's Traits or suggestions are still being worked out.</summary>
    public bool Working
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Each patcher's Traits as it lays them out; updated in place.</summary>
    public ObservableCollection<TraitLayoutViewModel> Layouts { get; } = [];

    /// <summary>The search's matches, grouped; updated in place.</summary>
    public ObservableCollection<TraitGroupViewModel> Groups { get; } = [];

    /// <summary>The fields set by hand the search finds; updated in place.</summary>
    public ObservableCollection<object> Fields { get; } = [];

    /// <summary>What is suggested for the selected records, by the qualified name of the Trait; shown by each Trait.</summary>
    public IReadOnlyDictionary<string, SuggestionViewModel> Suggested
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = new Dictionary<string, SuggestionViewModel>();

    /// <summary>What <see cref="AcceptAll"/> applies: every suggestion but those that clash, or only those of the Traits a search finds.</summary>
    public IReadOnlyList<ApplyTrait> Acceptable
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Says how many Traits <see cref="AcceptAll"/> applies.</summary>
    public string? AcceptAllText
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Names the Traits <see cref="AcceptAll"/> applies.</summary>
    public string? AcceptAllTip
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Accepts what is <see cref="Acceptable"/> as one undo step.</summary>
    public ReactiveCommand<Unit, Unit> AcceptAll { get; }

    public bool Empty
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Whether the records picked are of several types, so none are shown.</summary>
    public bool SeveralTypes { get; set; }

    /// <summary>Why nothing shows: no records selected, records of several types, or none of the Traits apply to them.</summary>
    public string EmptyText
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = Strings.TraitsEmpty;

    /// <summary>Whether anything typed is not set on the records shown.</summary>
    public bool HasTyped => TypedFields.Any(f => f.HasTyped);

    /// <summary>Sets what is typed on the records shown when it is called.</summary>
    /// <returns>Why any of it was refused.</returns>
    public async Task<IReadOnlyList<Exception>> SetTypedAsync()
    {
        List<Task> setting = [.. TypedFields.Where(f => f.HasTyped).Select(f => f.SetTypedAsync())];
        await Task.WhenAll(setting).ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
        return [.. setting.Select(t => t.Exception?.InnerException).OfType<Exception>()];
    }

    /// <summary>Drops what is typed, before other records are shown.</summary>
    public void ForgetTyped()
    {
        foreach (var field in TypedFields)
        {
            field.Forget();
        }
    }

    private IEnumerable<ITypedField> TypedFields => Record.TypedFields.Concat(_layouts.Values.SelectMany(l => l.Nodes).OfType<TraitFieldViewModel>().Select(f => f.Field));

    /// <param name="selection">The Traits and layouts for the selection.</param>
    /// <param name="selected">How many records are selected.</param>
    public void Show(TraitSelection selection, int selected)
    {
        Summary = selected == 0 ? null : Formats.Format(Formats.TraitsSelection, selected);
        Record.Show(selection.Manual, selection.StatRolls, selected > 0, selection.LinkTargets, selection.AttachPoints);
        Record.Warning = PrecombinedText.Of(selection.Precombined, selected);
        Record.Properties.Show(selection.Manual, selection.PropertyForms, selection.FormKinds);
        Entries.Show(selection.Entries);
        Distribute.Show(selection.Distribute);
        var records = selection.Records.Select(r => r.FormKey).ToList();
        if (!records.SequenceEqual(_records))
        {
            // a branch chosen by hand belongs to the records it was chosen for
            _chosen.Clear();
            Record.ClearMessage();
            Entries.ClearMessage();
        }
        _records = records;
        Mark(_records.SequenceEqual(_suggested) ? _held : []);
        _rows = [.. selection.Traits.Select(Row)];
        var states = selection.Traits.ToDictionary(s => s.Trait.QualifiedName, StringComparer.Ordinal);
        (_states, _facts) = (states, selection.Facts);
        Outfit.Show(_facts, states);
        // rows only for the selection's Traits, so none kept holds an earlier selection's states
        foreach (var name in _knownRows.Keys.Where(n => !states.ContainsKey(n)).ToList())
        {
            _knownRows.Remove(name);
        }
        var layouts = new List<TraitLayoutViewModel>();
        var tips = new GroupTips(selection.Traits.Select(s => s.Trait));
        foreach (var kept in _layouts.Values)
        {
            kept.Begin();
        }
        foreach (var (patcher, layout) in selection.Layouts.ByPatcher(l => l.Patcher))
        {
            if (!_layouts.TryGetValue(patcher.Id, out var cache))
            {
                _layouts[patcher.Id] = cache = new TraitLayoutCache(patcher.Name, _folds.Of(patcher.Id));
            }
            cache.Layout.Root = new TraitNodeBuilder(patcher, cache, states, selection.Records, _plan, Row, TraitIcon, BranchIcon, _chosen, tips, Suggested, _folds).Build(layout);
            if (cache.Layout.Root is not null)
            {
                layouts.Add(cache.Layout);
            }
        }
        foreach (var kept in _layouts.Values)
        {
            kept.End();
        }
        _shownLayouts.To(layouts);
        Rebuild();
    }

    /// <param name="records">The records the suggestions were made for.</param>
    /// <param name="suggestions">What Recipes suggest for them.</param>
    public void ShowSuggestions(IReadOnlyList<FormKey> records, IReadOnlyList<SuggestionState> suggestions)
    {
        var names = suggestions.DistinctBy(s => s.Trait.QualifiedName).ToDictionary(s => s.Trait.QualifiedName, s => s.Trait.Trait.Info.DisplayName);
        (_suggested, _held) = (records, suggestions.GroupBy(s => s.Trait.QualifiedName).ToDictionary(
            g => g.Key,
            g => new SuggestionViewModel([.. g], g.Select(s => s.Clash).OfType<string>().Select(c => names.GetValueOrDefault(c, c)).FirstOrDefault(), _act)));
        // the rows shown may still be the last selection's, which these must not mark
        if (records.SequenceEqual(_records))
        {
            Mark(_held);
        }
    }

    private void OfferAcceptAll()
    {
        var found = Searching ? Groups.SelectMany(g => g.Rows.Concat(g.Fields.Select(f => f.Row))).Select(r => r.State.Trait.QualifiedName).ToHashSet(StringComparer.Ordinal) : null;
        Acceptable = SuggestionStates.Accepting(Suggested.Where(s => found?.Contains(s.Key) ?? true).SelectMany(s => s.Value.States));
        List<string> names = [.. Acceptable.Select(a => a.Trait).Distinct().Select(t => Suggested[t].DisplayName)];
        AcceptAllText = Formats.Format(Formats.SuggestionAcceptAll, names.Count);
        AcceptAllTip = string.Join('\n', names.Prepend(Strings.SuggestionAcceptAllTip));
    }

    // on every row, select and list kept, as the next selection may reuse them
    private void Mark(Dictionary<string, SuggestionViewModel> suggested)
    {
        Suggested = suggested;
        foreach (var (name, row) in _knownRows)
        {
            row.Suggestion = suggested.GetValueOrDefault(name);
        }
        foreach (var node in _layouts.Values.SelectMany(l => l.Nodes))
        {
            (node switch
            {
                TraitSelectViewModel select => select.Suggested,
                TraitListViewModel list => list.Suggested,
                _ => null,
            })?.Show(suggested);
        }
        OfferAcceptAll();
    }

    /// <summary>Patcher sections to bring into view, as <see cref="Reveal"/> asks.</summary>
    public IObservable<TraitLayoutViewModel> Revealing => _revealing;

    /// <summary>Brings the section of the patcher offering a Trait into view and marks it for a moment, clearing a search, which hides the sections.</summary>
    /// <param name="qualifiedName">The Trait.</param>
    /// <returns>False when the records show no section of that patcher.</returns>
    public bool Reveal(string qualifiedName)
    {
        if (!_layouts.TryGetValue(QualifiedNames.PatcherOf(qualifiedName), out var cache) || !Layouts.Contains(cache.Layout))
        {
            return false;
        }
        Search = "";
        _unmarking?.Dispose();
        foreach (var layout in Layouts)
        {
            layout.Revealed = layout == cache.Layout;
        }
        _revealing.OnNext(cache.Layout);
        _unmarking = Observable.Timer(TimeSpan.FromSeconds(1.5), RxSchedulers.MainThreadScheduler).Subscribe(_ => cache.Layout.Revealed = false);
        return true;
    }

    public void Dispose()
    {
        Presets.Dispose();
        Outfit.Dispose();
        _search.Dispose();
        _unmarking?.Dispose();
        _revealing.OnCompleted();
        foreach (var cache in _layouts.Values)
        {
            cache.Dispose();
        }
    }

    private void Rebuild()
    {
        var search = Search.Trim();
        Searching = search.Length > 0;
        var tips = new GroupTips(_rows.Select(r => r.State.Trait));
        var fields = _layouts.Values.SelectMany(l => l.Nodes).OfType<TraitFieldViewModel>().DistinctBy(f => f.Row).ToDictionary(f => f.Row);
        var groups = _rows.Where(r => Searching && r.Matches(search) && (r.State.Trait.Trait is not IValueTrait || fields.ContainsKey(r)))
            .ByPatcher(r => r.State.Trait.Patcher)
            .GroupBy(r => Title(r.State.Trait))
            .Select(g =>
            {
                if (!_knownGroups.TryGetValue(g.Key, out var group))
                {
                    _knownGroups[g.Key] = group = new TraitGroupViewModel(g.Key, tips.Of(g.Key));
                }
                CollectionSync.To(group.Rows, [.. g.Where(r => !fields.ContainsKey(r))]);
                CollectionSync.To(group.Fields, [.. g.Select(fields.GetValueOrDefault).OfType<TraitFieldViewModel>()]);
                return group;
            })
            .ToList();
        foreach (var unshown in _knownGroups.Values.Except(groups))
        {
            unshown.Rows.Clear();
            unshown.Fields.Clear();
        }
        CollectionSync.To(Groups, groups);
        CollectionSync.To(Fields, Searching ? [.. Record.Matching(search)] : []);
        OfferAcceptAll();
        Empty = Searching ? Groups.Count == 0 && Fields.Count == 0 : Layouts.Count == 0;
        EmptyText = SeveralTypes ? Strings.TraitsSeveralTypes : _records.Count == 0 ? Strings.TraitsEmpty : Strings.TraitsNoneApply;
    }

    private TraitRowViewModel Row(TraitState state)
    {
        if (_knownRows.TryGetValue(state.Trait.QualifiedName, out var row))
        {
            (row.State, row.Selected) = (state, _records.Count);
            return row;
        }
        return _knownRows[state.Trait.QualifiedName] = new TraitRowViewModel(state, _plan) { Selected = _records.Count, Suggestion = Suggested.GetValueOrDefault(state.Trait.QualifiedName) };
    }

    private IconViewModel? TraitIcon(SessionTrait trait)
    {
        if (!_traitIcons.TryGetValue(trait.QualifiedName, out var icon))
        {
            _traitIcons[trait.QualifiedName] = icon = trait.Trait.Info.Icon is { } preview ? new IconViewModel(preview, _files) : null;
        }
        return icon;
    }

    private IconViewModel BranchIcon(string path, PreviewIcon icon)
    {
        if (!_branchIcons.TryGetValue(path, out var made))
        {
            _branchIcons[path] = made = new IconViewModel(icon, _files);
        }
        return made;
    }

    private static string Title(SessionTrait trait) =>
        string.Join(": ", new[] { trait.Patcher.Name, trait.Trait.Info.Category, trait.Trait.Info.Section }.OfType<string>());
}
