// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Coverage;
using PatchStudio.Core.Assets.Swf;
using PatchStudio.Core.Export;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Inspection;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>An open project: its file, its modlist, the records it shows and the Traits applied to them.</summary>
internal sealed class ProjectViewModel : ReactiveObject, IDisposable
{
    // records worked out between progress updates and chances to cancel
    private const int SuggestionBatch = 64;

    private readonly Task<ProjectSession>? _session;
    private readonly CompositeDisposable _subscriptions = [];
    private Project _saved;
    private bool _disposed;
    private readonly Subject<Unit> _changed = new();
    private readonly BehaviorSubject<BusyWork?> _runtimeWork = new(null);
    private readonly BehaviorSubject<bool> _changing = new(false);
    private readonly BehaviorSubject<BusyWork?> _suggesting = new(null);
    private readonly TraitsTab? _traits;
    private readonly IconFiles? _icons;
    private readonly ObservableCollection<TraitsTab> _kept = [];
    private readonly ConcurrentDictionary<(string Path, int Size), Task<DdsImage?>> _thumbnails = [];
    private readonly ConcurrentDictionary<(string Path, int Size), Task<DdsImage?>> _textures = [];
    private readonly ConcurrentDictionary<string, Task<SwfMovie?>> _movies = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="path">The project file, if saved.</param>
    /// <param name="project">The project as loaded.</param>
    /// <param name="readOnly">The file is from a newer version and cannot be saved.</param>
    /// <param name="library">The modlists.</param>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="options">Whether there is coverage and which patchers suggest.</param>
    /// <param name="layouts">The panel layouts the view lays the project out with.</param>
    /// <param name="previewSex">Whose mesh the 3D preview draws first, read as each record is shown.</param>
    public ProjectViewModel(string? path, Project project, bool readOnly, ModlistLibrary library, IReadOnlyList<IPatcher> patchers, SessionOptions options, LayoutLibrary layouts, Func<MaleFemaleGender> previewSex)
    {
        Layouts = layouts;
        Kept = new(_kept);
        Path = path;
        Project = project;
        _saved = project;
        ReadOnly = readOnly;
        var modlist = library.Find(project.ModlistId);
        ModlistName = modlist?.Name;
        Error = modlist is null ? Strings.ModlistNotFound : null;

        var canAct = this.WhenAnyValue(p => p.Session).Select(s => s is not null && !readOnly);
        Act = ReactiveCommand.CreateFromTask<IReadOnlyList<ProjectAction>>(step => ChangeAsync(s => s.Do(step)), canAct);
        Undo = ReactiveCommand.CreateFromTask(() => ChangeAsync(s => s.Undo()), this.WhenAnyValue(p => p.CanUndo).CombineLatest(canAct, (u, a) => u && a));
        Redo = ReactiveCommand.CreateFromTask(() => ChangeAsync(s => s.Redo()), this.WhenAnyValue(p => p.CanRedo).CombineLatest(canAct, (r, a) => r && a));
        NewLocation = ReactiveCommand.CreateFromTask(() => CreateLocationAsync([]), canAct);
        NewLocationFor = ReactiveCommand.CreateFromTask<IReadOnlyList<RecordRowViewModel>>(CreateLocationAsync, canAct);
        ApplySuggestionsFor = ReactiveCommand.CreateFromTask<IReadOnlyList<RecordRowViewModel>>(ApplySuggestionsAsync, canAct);
        _subscriptions.Add(Observable.Merge(Act.ThrownExceptions, Undo.ThrownExceptions, Redo.ThrownExceptions, NewLocation.ThrownExceptions, NewLocationFor.ThrownExceptions,
                ApplySuggestionsFor.ThrownExceptions)
            .Subscribe(e => ShowProblems([e.Message])));

        if (modlist?.Source.ReadGame() is { } game)
        {
            Opening = OpenStage.ScanningFiles;
            var progress = new Progress<OpenStage>(stage =>
            {
                if (!_disposed && Session is null)
                {
                    Opening = stage;
                }
            });
            var working = new Progress<RuntimeWork?>(w =>
            {
                if (!_disposed)
                {
                    _runtimeWork.OnNext(w is null ? null : new BusyWork(w.What, w.Done));
                }
            });
            _session = Task.Run(() => ProjectSession.Open(modlist.Open().Source, project, patchers, progress, options, working));
            _session.ContinueWith(Opened, TaskScheduler.FromCurrentSynchronizationContext());
            Records = new RecordListViewModel(ReadAsync, SameMeshesAsync, OutfitsAsync, SlotsAsync, BipedSlotNames.For(game), BipedSlotGroups.For(game), RacesAsync, StacksAsync, step => Act.Execute(step).Subscribe());
            Inspector = new InspectorViewModel(InspectAsync);
            // runtime frameworks' work first, then a change being applied, then the record list reading its records
            Busy = new BusyOverlay(Observable.CombineLatest(
                _runtimeWork, _suggesting, _changing, Records.WhenAnyValue(r => r.Status),
                (runtime, suggesting, changing, reading) =>
                    runtime ?? suggesting ?? (changing ? new BusyWork(Strings.UpdatingProject, null) : reading is null ? null : new BusyWork(reading, null))));
            _subscriptions.Add(Busy);
            var icons = new IconFiles(MovieAsync, SvgAsync);
            Previews = new PreviewsViewModel(PreviewAsync, icons);
            Model = new ModelViewModel(ModelsAsync, TextureAsync, path =>
            {
                Texture!.Open(path);
                ShowPanel.Execute("Texture").Subscribe();
            });
            Mesh3D = new Mesh3DViewModel(MeshFilesAsync, DrawAsync, BodyFilesAsync, options.Coverage ? RaysAsync : null, previewSex);
            Texture = new TextureViewerViewModel(ModelsAsync, FullTextureAsync);
            _traits = new TraitsTab(Strings.EditorTitle, _session, Records.WhenAnyValue(r => r.SelectedRows)
                .Merge(_changed.Select(_ => Records.SelectedRows))
                .Throttle(TimeSpan.FromMilliseconds(100))
                .Select(rows => new TraitsTarget(Records.Kind, rows)), Act, icons, ShowProblems);
            _icons = icons;
            CurrentTraits = _traits;
            References = new ReferencesViewModel(ReferenceRowsAsync, ChangeReferencesAsync, BasesAsync, KeepReferences);
            _subscriptions.Add(References);
            _subscriptions.Add(Observable.Switch(this.WhenAnyValue(p => p.CurrentTraits).Select(tab => tab?.ShownTargets ?? Observable.Return(new TraitsTarget(null, []))))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(References.Show));
            _subscriptions.Add(Records.KeepTraits.Subscribe(rows =>
            {
                var target = new TraitsTarget(Records.Kind, rows);
                var title = rows is [var row] ? row.Name : Formats.Format(Formats.TraitsSelection, rows.Count);
                _kept.Add(new TraitsTab(title, _session, _changed.Select(_ => target).StartWith(target), Act, icons, ShowProblems));
            }));
            _subscriptions.Add(_changed.Subscribe(_ => Records.RefreshSlots()));
            _subscriptions.Add(Records.NewLocation.Subscribe(rows => NewLocationFor.Execute(rows).Subscribe(_ => { }, _ => { })));
            _subscriptions.Add(Records.ApplySuggestions.Subscribe(rows => ApplySuggestionsFor.Execute(rows).Subscribe(_ => { }, _ => { })));
            _subscriptions.Add(Records.WhenAnyValue(r => r.Selected)
                .Merge(_changed.Select(_ => Records.Selected))
                .Where(row => row is not null && Records.Kind is not null)
                .Subscribe(row =>
                {
                    Inspector.Show(Records.Kind!, row!.Record);
                    Previews!.Show(Records.Kind!, row.Record);
                }));
            // models and textures come from the load order alone, so project changes leave them be
            _subscriptions.Add(Records.WhenAnyValue(r => r.Selected)
                .Where(row => row is not null && Records.Kind is not null)
                .DistinctUntilChanged(row => (Records.Kind, row!.Record.FormKey))
                .Subscribe(row =>
                {
                    Model!.Show(Records.Kind!, row!.Record);
                    Mesh3D!.Show(Records.Kind!, row.Record);
                    Texture!.Show(Records.Kind!, row.Record);
                }));
        }
    }

    public LayoutLibrary Layouts { get; }

    /// <summary>The project as it stands, actions included.</summary>
    public Project Project
    {
        get => Session?.Project ?? field;
        private init;
    }

    /// <summary>Where the project was last saved; null until it is.</summary>
    public string? Path
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool ReadOnly { get; }

    public string? ModlistName { get; }

    public string? Error { get; }

    /// <summary>The open project; null while it opens or when its modlist cannot be read.</summary>
    public ProjectSession? Session
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What opening the project is doing, while it is.</summary>
    public string? Status => Opening is { } stage ? OpenStages.Text(stage) : null;

    /// <summary>How much of opening the project is done, from 0 to 1.</summary>
    public double Progress => Opening is { } stage ? OpenStages.Done(stage) : 1;

    // the step opening is at; null once the session has opened or failed to
    private OpenStage? Opening
    {
        get;
        set
        {
            field = value;
            this.RaisePropertyChanged(nameof(Status));
            this.RaisePropertyChanged(nameof(Progress));
        }
    }

    /// <summary>Traits, Recipes or records the project names that are gone, rule lines not reproduced, and failures.</summary>
    public IReadOnlyList<string> Problems
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>How many problems there are; null when there are none.</summary>
    public string? ProblemSummary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether runtime frameworks' installed rules count as part of the records.</summary>
    public bool UseBaseline
    {
        get => Session?.UseBaseline ?? true;
        set
        {
            if (Session is { } session && session.UseBaseline != value)
            {
                session.UseBaseline = value;
                this.RaisePropertyChanged();
                _changed.OnNext(Unit.Default);
            }
        }
    }

    public bool CanUndo
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the actions or formats differ from the file's.</summary>
    public bool IsDirty
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What the window and prompts call the project.</summary>
    public string DisplayName => Path is { } saved ? System.IO.Path.GetFileNameWithoutExtension(saved) : ModlistName ?? Strings.UntitledProject;

    /// <param name="type">The kind of Edit.</param>
    /// <param name="writer">The writer ID to write it with in patcher config exports; null to leave it out.</param>
    public void ChooseFormat(EditType type, string? writer)
    {
        Session!.ChooseFormat(type, writer);
        IsDirty = !Session.Project.SameAs(_saved);
    }

    /// <summary>Records that the project as it stands is what the file holds.</summary>
    public void MarkSaved()
    {
        _saved = Project;
        IsDirty = false;
        this.RaisePropertyChanged(nameof(DisplayName));
    }

    public bool CanRedo
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Asks the view to drop the saved panel layout for the default one.</summary>
    public ReactiveCommand<Unit, Unit> ResetLayout { get; } = ReactiveCommand.Create(() => { });

    /// <summary>Asks the view to lay its panels out as chosen.</summary>
    public ReactiveCommand<LayoutChoice, LayoutChoice> ApplyLayout { get; } = ReactiveCommand.Create<LayoutChoice, LayoutChoice>(c => c);

    /// <summary>Asks the view to bring a panel to the front by id, reopening it if closed.</summary>
    public ReactiveCommand<string, string> ShowPanel { get; } = ReactiveCommand.Create<string, string>(id => id);

    /// <summary>Asks the view to save its panel layout under a name, before the caller goes on.</summary>
    public Interaction<string, Unit> SaveLayout { get; } = new();

    /// <summary>Records actions as one undo step and replays the project.</summary>
    public ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> Act { get; }

    public ReactiveCommand<Unit, Unit> Undo { get; }

    /// <summary>Asks for a location of the project's own and creates it.</summary>
    public ReactiveCommand<Unit, Unit> NewLocation { get; }

    /// <summary>Asks for a location of the project's own and creates it with the cells in it.</summary>
    public ReactiveCommand<IReadOnlyList<RecordRowViewModel>, Unit> NewLocationFor { get; }

    /// <summary>Applies every suggestion for the records, and what follows from them, as one undo step; clashing ones are left and listed as problems.</summary>
    public ReactiveCommand<IReadOnlyList<RecordRowViewModel>, Unit> ApplySuggestionsFor { get; }

    /// <summary>Asks the user what a new location is called and where it sits: true to create it.</summary>
    public Interaction<NewLocationViewModel, bool> AskNewLocation { get; } = new();

    public ReactiveCommand<Unit, Unit> Redo { get; }

    /// <summary>The record list; null when the modlist cannot be read.</summary>
    public RecordListViewModel? Records { get; }

    /// <summary>The selected record's fields; null when the modlist cannot be read.</summary>
    public InspectorViewModel? Inspector { get; }

    /// <summary>Work the window is shaded for; null without a modlist.</summary>
    public BusyOverlay? Busy { get; }

    /// <summary>How mods show the selected record; null when the modlist cannot be read.</summary>
    public PreviewsViewModel? Previews { get; }

    /// <summary>The meshes and textures of the selected record; null when the modlist cannot be read.</summary>
    public ModelViewModel? Model { get; }

    /// <summary>The selected record drawn in 3D; null when the modlist cannot be read.</summary>
    public Mesh3DViewModel? Mesh3D { get; }

    /// <summary>One of the selected record's textures at full size; null when the modlist cannot be read.</summary>
    public TextureViewerViewModel? Texture { get; }

    /// <summary>The Traits for the selected records; null when the modlist cannot be read.</summary>
    public TraitsViewModel? Traits => _traits?.Traits;

    /// <summary>The live Traits tab's records, as Traits or as rules.</summary>
    public TraitsDocumentViewModel? Document => _traits?.Document;

    /// <summary>The placed references of the base objects the current Traits tab shows; null when the modlist cannot be read.</summary>
    public ReferencesViewModel? References { get; }

    /// <summary>The Traits tab in front: a kept one, or the selection's, which setting null picks; set by the view.</summary>
    public TraitsTab? CurrentTraits
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? _traits);
    }

    /// <summary>Traits kept for the records they were opened on, in the order opened.</summary>
    public ReadOnlyObservableCollection<TraitsTab> Kept { get; }

    /// <summary>Closes a kept tab of Traits.</summary>
    public void Release(TraitsTab tab)
    {
        if (_kept.Remove(tab))
        {
            if (ReferenceEquals(CurrentTraits, tab))
            {
                CurrentTraits = null;
            }
            tab.Dispose();
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _subscriptions.Dispose();
        _changed.Dispose();
        _runtimeWork.Dispose();
        _changing.Dispose();
        _suggesting.Dispose();
        _traits?.Dispose();
        foreach (var tab in _kept)
        {
            tab.Dispose();
        }
        Inspector?.Dispose();
        Previews?.Dispose();
        Model?.Dispose();
        Mesh3D?.Dispose();
        Texture?.Dispose();
        Records?.Dispose();
    }

    private void Opened(Task<ProjectSession> opened)
    {
        if (_disposed)
        {
            return;
        }
        Opening = null;
        if (opened.IsFaulted)
        {
            ShowProblems([opened.Exception.GetBaseException().Message]);
            return;
        }
        Session = opened.Result;
        Records?.Offer(Session.Records.Kinds);
        Refresh(Session.Replay);
    }

    // Execute runs a command whatever its canExecute says
    private async Task ChangeAsync(Func<ProjectSession, ReplayResult> change)
    {
        if (ReadOnly)
        {
            ShowProblems([Strings.ProjectReadOnly]);
            return;
        }
        var session = Session!;
        var created = Created(session);
        ReplayResult replay;
        _changing.OnNext(true);
        try
        {
            replay = await Task.Run(() => change(session)).ConfigureAwait(true);
        }
        finally
        {
            if (!_disposed)
            {
                _changing.OnNext(false);
            }
        }
        if (_disposed)
        {
            return;
        }
        Refresh(replay);
        if (!created.SetEquals(Created(session)))
        {
            Records?.Reload();
        }
        _changed.OnNext(Unit.Default);
    }

    // the references of a tab's base objects; a tab of references or of nothing has none
    private async Task<IReadOnlyList<ReferenceRowViewModel>> ReferenceRowsAsync(TraitsTarget target)
    {
        var session = await _session!.ConfigureAwait(false);
        if (target is not { Kind: { } kind, Rows.Count: > 0 } || session.Records.PlacedKinds.Contains(kind))
        {
            return [];
        }
        var bases = target.Rows.ToDictionary(r => r.Record.FormKey, r => r.Record.Name ?? r.Record.EditorId ?? r.Record.FormKey.ToString());
        var references = await session.ReferencesOf(bases.Keys).ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var cells = session.Records.Catalog(session.Records.Kind("Cell"));
            // the base the last runtime framework to swap it gives each reference, such as Base Object Swapper
            var swapped = references.GroupBy(r => r.Kind)
                .SelectMany(g => session.Contexts(session.Records.PlacedKind(g.Key), g.Select(r => r.Summary)))
                .Select(c => (c.FormKey, Base: session.Baseline(c).Select(e => e.Edit.Change).OfType<Contract.Edits.SetLink>()
                    .LastOrDefault(s => s.Link == Contract.Edits.RecordLink.BaseObject)?.Value))
                .Where(c => c.Base is not null)
                .ToDictionary(c => c.FormKey, c => c.Base!.Value);
            var names = session.Records.Resolve(swapped.Values.Distinct(), [])
                .ToDictionary(r => r.Key, r => (r.Value.Record as Mutagen.Bethesda.Plugins.Aspects.INamedGetter)?.Name ?? r.Value.Record.EditorID ?? r.Key.ToString());
            return (IReadOnlyList<ReferenceRowViewModel>)[.. references.Select(r => new ReferenceRowViewModel(
                r, bases.GetValueOrDefault(r.Base) ?? r.Base.ToString(), cells.Find(r.Cell)?.EditorId ?? r.Cell.ToString(),
                swapped.TryGetValue(r.Reference, out var runtime) ? names.GetValueOrDefault(runtime) ?? runtime.ToString() : ""))];
        }).ConfigureAwait(false);
    }

    private async Task<int> ChangeReferencesAsync(IReadOnlyList<IndexedReference> references, ManualChange change)
    {
        var session = Session!;
        var step = await Task.Run(() =>
        {
            IReadOnlyList<Contract.IRecordContext> records = [.. references.GroupBy(r => r.Kind)
                .SelectMany(g => session.Contexts(session.Records.PlacedKind(g.Key), g.Select(r => r.Summary)))];
            return change(records, session.Replay, session.Modlist, session.Writers);
        }).ConfigureAwait(true);
        if (step.Actions.Count > 0)
        {
            await Act.Execute(step.Actions);
        }
        return step.Skipped.Count;
    }

    // the records of the types the references' base objects are, so a chair is swapped for furniture
    private async Task<IReadOnlyList<LinkChoice>> BasesAsync(IReadOnlyList<IndexedReference> references)
    {
        var session = Session!;
        return await Task.Run(() => (IReadOnlyList<LinkChoice>)[.. session.Records.Resolve([.. references.Select(r => r.Base).Distinct()], []).Values
            .Select(r => r.Kind).Distinct().SelectMany(k => session.Catalog(k).Records)
            .Select(r => new LinkChoice(r.FormKey, LinkChoice.Of(r))).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)]).ConfigureAwait(true);
    }

    private void KeepReferences(IReadOnlyList<IndexedReference> references)
    {
        foreach (var group in references.GroupBy(r => r.Kind))
        {
            var kind = Session!.Records.PlacedKind(group.Key);
            IReadOnlyList<RecordRowViewModel> rows = [.. group.Select(r => new RecordRowViewModel(r.Summary, new Dictionary<int, string>()))];
            var target = new TraitsTarget(kind, rows);
            var title = rows is [var row] ? row.Record.FormKey.ToString() : Formats.Format(Formats.TraitsSelection, rows.Count);
            _kept.Add(new TraitsTab(title, _session!, _changed.Select(_ => target).StartWith(target), Act, _icons!, ShowProblems));
        }
    }

    private static HashSet<FormKey> Created(ProjectSession session) => [.. ProjectRecords.Created(session.Project.Actions).Select(c => c.Record)];

    private async Task CreateLocationAsync(IReadOnlyList<RecordRowViewModel> cells)
    {
        var session = Session!;
        var kind = Records?.Kind;
        var locations = session.Records.Kind(RecordLinks.Takes(RecordLink.Location)!);
        var asked = new NewLocationViewModel(await Task.Run(() => session.Catalog(locations).Records).ConfigureAwait(true), cells.Count);
        if (!await AskNewLocation.Handle(asked).ConfigureAwait(true))
        {
            return;
        }
        var step = await Task.Run(() => NewLocations.Plan(
            session.Project.Actions, asked.EditorId.Trim(), asked.GivenName, asked.GivenParent,
            cells.Count == 0 || kind is null ? [] : session.Contexts(kind, cells.Select(r => r.Record)), session.Replay, session.Writers)).ConfigureAwait(true);
        await ChangeAsync(s => s.Do(step.Actions)).ConfigureAwait(true);
        if (step.Skipped.Count > 0)
        {
            ShowProblems([Formats.Format(Formats.EditSkipped, step.Skipped.Count)]);
        }
    }

    private void Refresh(ReplayResult replay)
    {
        var session = Session!;
        IsDirty = !session.Project.SameAs(_saved);
        CanUndo = session.CanUndo;
        CanRedo = session.CanRedo;
        string[] problems =
        [
            .. session.Patchers.Failures.Select(f => Formats.Format(Formats.PatchersFailed, f.Patcher.Name, f.Error.Message)),
            .. session.BaselineProblems.SelectMany(p => p.Problems.Select(line => Formats.Format(Formats.BaselineProblems, p.Layer, line))),
            .. replay.Problems,
        ];
        ShowProblems(problems);
        var manual = replay.Edits.Where(e => e.Origin is ProjectOrigin { ByHand: true }).Select(e => e.Edit.Target).ToHashSet();
        Records?.Mark(record => manual.Contains(record) || (replay.Traits.TryGetValue(record, out var traits) && traits.Count > 0), record => replay.Flags.GetValueOrDefault(record));
    }

    private async Task ApplySuggestionsAsync(IReadOnlyList<RecordRowViewModel> rows)
    {
        if (Records?.Kind is not { } kind || rows.Count == 0)
        {
            return;
        }
        var session = Session!;
        using var cancel = new CancellationTokenSource();
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        List<SuggestionState> states = [];
        var done = 0;
        try
        {
            foreach (var batch in rows.Chunk(SuggestionBatch))
            {
                _suggesting.OnNext(new BusyWork(Formats.Format(Formats.ApplyingSuggestions, done, rows.Count), (double)done / rows.Count, stop));
                states.AddRange(await Task.Run(() =>
                {
                    var replay = session.Replay;
                    var records = session.Contexts(kind, batch.Select(r => r.Record));
                    return SuggestionStates.For(session.Patchers, replay, TraitStates.Effective(replay, records, session.Modlist, session.Baseline, cancel.Token), session.Modlist, cancel.Token);
                }, cancel.Token).ConfigureAwait(true));
                done += batch.Length;
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            _suggesting.OnNext(null);
        }
        if (SuggestionStates.Accepting(states) is { Count: > 0 } accepting)
        {
            await ChangeAsync(s => s.Do(accepting)).ConfigureAwait(true);
        }
        var names = rows.ToDictionary(r => r.Record.FormKey, r => r.Name);
        var clashes = states.Where(s => s.Clash is not null && string.CompareOrdinal(s.Trait.QualifiedName, s.Clash) < 0)
            .SelectMany(s => s.Records.Select(r => Formats.Format(Formats.SuggestionsLeftClashing, names[r], s.Trait.Trait.Info.DisplayName,
                session.Patchers.FindTrait(s.Clash!)?.Trait.Info.DisplayName ?? s.Clash)))
            .ToArray();
        if (clashes.Length > 0)
        {
            ShowProblems(clashes);
        }
    }

    private void ShowProblems(string[] problems)
    {
        Problems = problems;
        ProblemSummary = problems.Length == 0 ? null : Formats.Format(Formats.ProjectProblems, problems.Length);
    }

    private async Task<InspectedRecord> InspectAsync(RecordKind kind, RecordSummary record)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            session.Contexts(kind, [record]);
            return RecordInspector.Read(
                session.Records.Data, kind, record, session.Layers(record.FormKey, Strings.EditsLayer), session.Modlist.KeywordEditorId);
        }).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<ModelInfo>> ModelsAsync(RecordKind kind, RecordSummary record)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Of(session, session.Contexts(kind, [record]).Single())).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<ModelFile>> MeshFilesAsync(RecordKind kind, RecordSummary record)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Files(session, session.Contexts(kind, [record]).Single())).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<ModelFile>> BodyFilesAsync(RecordKind kind, RecordSummary record)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Body(session, session.Contexts(kind, [record]).Single())).ConfigureAwait(false);
    }

    [SuppressMessage("Design", "CA1031", Justification = "A texture header that does not read leaves the shape untextured")]
    private static (int Width, int Height)? Untrusted(Func<(int Width, int Height)?> read)
    {
        try
        {
            return read();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<RenderPart>> RaysAsync(RecordKind kind, RecordSummary record, MaleFemaleGender sex)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var results = CoverageDebug.Results(session, session.Contexts(kind, [record]).Single(), sex);
            return (IReadOnlyList<RenderPart>)[.. CoverageRayMesh.Of(results.SelectMany(r => r.Hits ?? [])).Select(p =>
                new RenderPart(p.Beyond ? p.Part with { Shape = p.Part.Shape with { Alpha = new ShapeAlpha(true, false, 0) } } : p.Part, RayColour(p.Kind, p.Beyond), null))];
        }).ConfigureAwait(false);
    }

    // one pixel, blue green red alpha; past the cloth at half alpha, so it shows through
    private static DdsImage RayColour(RayKind kind, bool beyond)
    {
        var alpha = beyond ? (byte)128 : (byte)255;
        byte[] bgra = kind switch
        {
            RayKind.Blocked => [110, 200, 80, alpha],
            RayKind.SeeThrough => [60, 200, 230, alpha],
            _ => [70, 70, 220, 255],
        };
        return new DdsImage(1, 1, bgra);
    }

    private async Task<IReadOnlyList<RenderPart>> DrawAsync(ModelFile file)
    {
        var session = await _session!.ConfigureAwait(false);
        var parts = await Task.Run(() => ModelAssets.Geometry(session, file)).ConfigureAwait(false);
        return await Task.WhenAll(parts.Select(async part =>
        {
            // skin is never shown: a pattern the size of its texture stands in, whichever mesh carries it
            if (part.Shape.Skin)
            {
                var size = part.Shape.Textures is [{ Length: > 0 } skin, ..] ? await Task.Run(() => Untrusted(() => ModelAssets.TextureSize(session, skin))).ConfigureAwait(false) : null;
                return new RenderPart(part, size is var (w, h) ? TestPattern.Checker(w, h, 1024) : TestPattern.Checker(1024, 1024), null);
            }
            var diffuse = part.Shape.Textures is [{ Length: > 0 } d, ..] ? DrawnTexture(d) : Task.FromResult<DdsImage?>(null);
            var normal = part.Shape.Textures is [_, { Length: > 0 } n, ..] ? DrawnTexture(n) : Task.FromResult<DdsImage?>(null);
            return new RenderPart(part, await diffuse.ConfigureAwait(false), await normal.ConfigureAwait(false));
        })).ConfigureAwait(false);
    }

    // a texture that is missing or does not decode, for whatever reason, leaves its shape untextured
    [SuppressMessage("Design", "CA1031", Justification = "Third-party texture data can fail to decode in any way; the shape is drawn without it")]
    private async Task<DdsImage?> DrawnTexture(string path)
    {
        try
        {
            return await TextureAsync(path, 1024).ConfigureAwait(false);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // thumbnails repeat across shapes and records, so each is decoded once while few are kept
    private Task<DdsImage?> TextureAsync(string path, int maxSize)
    {
        // thumbnails are small and many; textures for the 3D view are 64 times larger, so few are kept
        var (cache, limit) = maxSize <= 256 ? (_thumbnails, 512) : (_textures, 48);
        if (cache.Count > limit)
        {
            cache.Clear();
        }
        return cache.GetOrAdd((path.ToUpperInvariant(), maxSize), async key =>
        {
            var session = await _session!.ConfigureAwait(false);
            return await Task.Run(() => ModelAssets.Texture(session, path, maxSize)).ConfigureAwait(false);
        });
    }

    // icon files are few and shared by many records, so each is read once while few are kept
    private Task<SwfMovie?> MovieAsync(string path)
    {
        if (_movies.Count > 32)
        {
            _movies.Clear();
        }
        return _movies.GetOrAdd(path, async key =>
        {
            var session = await _session!.ConfigureAwait(false);
            return await Task.Run(() => IconAssets.Movie(session, key)).ConfigureAwait(false);
        });
    }

    private async Task<string?> SvgAsync(string path)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => IconAssets.Svg(session, path)).ConfigureAwait(false);
    }

    // one texture is viewed at a time, so it is not kept
    private async Task<DdsImage?> FullTextureAsync(string path)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Texture(session, path)).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<OutfitGroup>> OutfitsAsync()
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => Outfits.Of(session)).ConfigureAwait(false);
    }

    private async Task<RecordPreviews> PreviewAsync(RecordKind kind, RecordSummary record)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            session.Contexts(kind, [record]);
            return new RecordPreviews(session.Patchers.Previews.Any(p => p.Info.RecordTypes.Contains(kind.Name)), session.Previews(record.FormKey));
        }).ConfigureAwait(false);
    }

    private async Task<IReadOnlySet<FormKey>> SameMeshesAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, bool textures)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => SameMeshes.As(session.Records, kind, records, textures)).ConfigureAwait(false);
    }

    private async Task<IReadOnlyDictionary<FormKey, IReadOnlySet<int>?>> SlotsAsync(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => session.EffectiveSlots(kind, records)).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<IReadOnlyList<FormKey>>> StacksAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, bool textures)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => SameMeshes.Stacks(session.Records, kind, records, textures)).ConfigureAwait(false);
    }

    private async Task<RaceSupport> RacesAsync(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => ArmorRaces.Of(session.Records, kind, records)).ConfigureAwait(false);
    }

    private async Task<RecordCatalog> ReadAsync(RecordKind kind)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => session.Catalog(kind)).ConfigureAwait(false);
    }
}
