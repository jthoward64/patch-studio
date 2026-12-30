// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Placement;
using PatchStudio.Core.Records.Sets;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Inspection;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Traits;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>An open project: its file, its modlist, the records it shows and the Traits applied to them.</summary>
internal sealed class ProjectViewModel : ReactiveObject, IProblemList, IDisposable
{
    // replaced as the project moves to the modlist read again
    private Task<ProjectSession>? _session;
    // what is heard of the session open now
    private readonly SerialDisposable _hearing = new();
    // whether the views are being given the records of the modlist read again
    private bool _moving;
    // counts the times they were
    private int _moves;
    private readonly CompositeDisposable _subscriptions = [];
    private bool _disposed;
    // what the project opened with, held before its session does and until whatever takes it over does
    [SuppressMessage("Usage", "CA2213", Justification = "Dispose lets go of it off the UI thread")]
    private readonly LayerHolds _files;
    // what a change replayed to; null once the frameworks read the framework layers again, when any record may show otherwise
    private readonly Subject<ReplayResult?> _changed = new();
    // the records each framework rebuild may show otherwise, null for any
    private readonly Subject<IReadOnlySet<FormKey>?> _rebuilt = new();
    // the records the changes since the frameworks last read the project's layers touched, null for any
    private HashSet<FormKey>? _awaitingFrameworks;
    // the frameworks' problems as last shown
    private readonly BehaviorSubject<BusyWork?> _runtimeWork = new(null);
    private readonly ChangeQueue _changes = new();
    private readonly ProjectWork _working = new();
    private readonly ProjectWork _running = new();
    private readonly Notices _notices;
    private readonly Func<MaleFemaleGender> _previewSex;
    private readonly ProjectQueries? _queries;
    private readonly RecipeRunner _recipes;
    private readonly Synthesis.SynthesisRunner _synthesis;
    private readonly PgPatcher.PgPatcherRunner _pgPatcher;
    private readonly Pandora.PandoraRunner _pandora;
    private readonly LipSync.LipRunner _lips;
    private readonly VoiceSynth.SynthRunner _synth;
    private readonly NpcAppearance.NpcAppearanceRunner _npcAppearance;
    private readonly Tools.DerivedLayerRunner _derived;
    private readonly DynDolod.LodRunners _lod;
    private readonly CustomPrograms.ProgramRunner _programs;
    private readonly Previsibine.PrevisRunner _previs;
    private readonly Tools.LayerBuilders _builders;
    private readonly BodySlide.BodySlideRunner _bodySlide;
    private readonly OutfitWorkspace? _outfits;
    private readonly NpcWorkspace? _npcs;
    private readonly Tools.ModlistWatch _watch;
    private readonly IconFiles? _icons;
    private readonly ObservableCollection<TraitsTab> _kept = [];
    private readonly Func<bool>? _syncsOn;
    private readonly LeftOffKeeper _leftOff;

    /// <param name="path">The project's folder.</param>
    /// <param name="project">The project as loaded.</param>
    /// <param name="readOnly">The file is from a newer version and cannot be saved.</param>
    /// <param name="modlist">The modlist the project is bound to; null opens it read only, its layers shown and nothing else.</param>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="options">Whether mesh shape is measured and which patchers suggest.</param>
    /// <param name="layouts">The panel layouts the view lays the project out with.</param>
    /// <param name="filters">The record list's filters saved by name, for every project.</param>
    /// <param name="presets">The user's presets, for every project.</param>
    /// <param name="runs">What each type of Recipe run was last run with, for every project.</param>
    /// <param name="leftOff">Where the user left off in each project, restored as this one opens and kept as it changes.</param>
    /// <param name="previewSex">Whose mesh the 3D preview draws first, read as each record is shown.</param>
    /// <param name="machine">The computer, as health checks see it.</param>
    /// <param name="syncsOn">Whether the Outfit view's Sync may turn itself on where women's and men's keywords match, read as each selection is shown; on when null.</param>
    /// <param name="saved">The project as its folder holds it, changes measured against it; <paramref name="project"/> when null.</param>
    public ProjectViewModel(
        string path, Project project, bool readOnly, Core.Modlists.Modlist? modlist, IReadOnlyList<IPatcher> patchers, SessionOptions options, LayoutLibrary layouts, SavedFilters filters, UserPresets presets, RunSettings runs,
        LeftOffFiles leftOff, Func<MaleFemaleGender> previewSex, Health.Machine machine, Func<bool>? syncsOn = null, Project? saved = null)
    {
        _syncsOn = syncsOn;
        Layouts = layouts;
        Kept = new(_kept);
        Path = path;
        Project = project;
        Saved = saved ?? project;
        _files = LayerHolds.Of(project);
        NewerVersion = readOnly;
        ModlistId = modlist?.Id;
        ReadOnly = readOnly || modlist is null;
        _previewSex = previewSex;
        ModlistName = modlist is null ? null : ModlistNames.Of(modlist);
        Error = modlist is null ? Strings.ProjectUnbound : null;

        var canAct = this.WhenAnyValue(p => p.Session).Select(s => s is not null && !readOnly);
        Plan = ReactiveCommand.CreateFromTask<Func<ProjectSession, IReadOnlyList<ProjectAction>>>(PlannedAsync, canAct);
        Act = ReactiveCommand.CreateFromTask<IReadOnlyList<ProjectAction>>(StepAsync, canAct);
        var canStart = canAct.CombineLatest(Idle, (a, i) => a && i);
        Undo = ReactiveCommand.CreateFromTask(() => ChangeAsync((s, p) => s.Undo(p)), this.WhenAnyValue(p => p.CanUndo).CombineLatest(canStart, (u, a) => u && a));
        Redo = ReactiveCommand.CreateFromTask(() => ChangeAsync((s, p) => s.Redo(p)), this.WhenAnyValue(p => p.CanRedo).CombineLatest(canStart, (r, a) => r && a));
        CreateRecord = ReactiveCommand.CreateFromTask<NewRecordRequest>(CreateRecordAsync, canStart);
        CreateOutfits = ReactiveCommand.CreateFromTask<IReadOnlyList<RecordRowViewModel>>(CreateOutfitsAsync, canStart);
        AddToLootLists = ReactiveCommand.CreateFromTask<IReadOnlyList<RecordRowViewModel>>(AddToLootListsAsync, canStart);
        _recipes = new RecipeRunner(() => Session, ChangeAsync, GenerateAsync, (layer, step) => RerunIntoAsync(layer, step), _working, () => _disposed, AskRunRecipes, AskFollowOns, ShowRunResult, runs, ShowProblems, FollowPluginsAsync);
        _notices = new Notices(ShowNotice);
        _watch = new Tools.ModlistWatch(() => Session, () => modlist!.Open().Source, TakeAsync, _notices);
        ToolLayers = new Tools.ToolLayers(GenerateAsync, RerunIntoAsync, _working, _notices, ShowProblems, _watch, () => Session, () => _builders!.ReadyAsync(null));
        string[] applications = modlist?.Source is Core.Modlists.Sources.AmethystProfile amethyst ? [System.IO.Path.Combine(amethyst.StagingDirectory, "Applications")] : [];
        DynDolod = new(applications);
        SynthesisConfigs = Synthesis.SynthesisConfigs.Installed(applications);
        _synthesis = new Synthesis.SynthesisRunner(
            () => Session, ToolLayers, c => SynthesisRegistryAsync(c), () => SynthesisTools(), AskSynthesisTools, AskSynthesisPatcher, AskSynthesisSettings, AskSynthesisSource, AskSynthesisWrites, () => SynthesisCache, () => SynthesisConfigs,
            () => Trusted);
        _programs = new CustomPrograms.ProgramRunner(() => Session, ToolLayers, AskPrograms, () => Programs, ShowProblems, () => Trusted);
        _previs = new Previsibine.PrevisRunner(() => Session, ToolLayers, AskPrevis, () => PrevisCache);
        AskPgPatcher = new(ShowNotice);
        BuiltMod = new(ShowProblems);
        AskDynDolod = new(AskProgram);
        var builds = new Tools.LayerBuilds(() => Session, ChangeAsync, _working, ShowProblems, _notices, _watch, BuiltMod, RefreshLayers);
        _bodySlide = new BodySlide.BodySlideRunner(() => Session, ChangeAsync, builds, _working, ShowProblems, () => BodySlideCache, ActivateAsync);
        _pgPatcher = new PgPatcher.PgPatcherRunner(() => Session, ChangeAsync, builds, AskPgPatcher, () => PgPatcher, () => BodySlideCache);
        _pandora = new Pandora.PandoraRunner(() => Session, ChangeAsync, builds, AskBehaviors, () => PandoraCache);
        _lips = new LipSync.LipRunner(() => Session, ChangeAsync, builds, _working, ShowProblems, AskLips, AskProgram, () => Lips, () => Downloads);
        _synth = new VoiceSynth.SynthRunner(() => Session, ChangeAsync, builds, _working, ShowProblems, AskSynth, AskProgram, () => Synth, () => Downloads);
        _npcAppearance = new NpcAppearance.NpcAppearanceRunner(ChangeAsync, builds);
        _derived = new Tools.DerivedLayerRunner(() => Session, ChangeAsync, builds, AskRestoredFields);
        _lod = new DynDolod.LodRunners(
            new DynDolod.DynDolodRunner(() => Session, ChangeAsync, builds, AskDynDolod, () => DynDolod, () => Downloads),
            new DynDolod.TerrainRunner(() => Session, ChangeAsync, builds, AskDynDolod, () => DynDolod, () => Downloads),
            new DynDolod.GrassRunner(() => Session, ChangeAsync, builds, AskDynDolod, () => DynDolod, () => Downloads),
            new DynDolod.EasyLodF4Runner(() => Session, ChangeAsync, builds, AskDynDolod, () => DynDolod),
            new DynDolod.LodliteRunner(() => Session, ChangeAsync, builds, AskDynDolod, () => DynDolod));
        RunRecipesFor = ReactiveCommand.CreateFromTask<IReadOnlyList<RecordRowViewModel>>(_recipes.AskAndRunAsync, canAct);
        RunRecipes = ReactiveCommand.CreateFromTask(_recipes.AskAndRunEverywhereAsync, canStart);
        RunRecipesOn = ReactiveCommand.CreateFromTask<(string Type, IReadOnlyList<FormKey> Records)>(run => _recipes.AskAndRunOnAsync(run.Type, run.Records), canStart);
        _builders = new Tools.LayerBuilders(() => Session, [_bodySlide, _pgPatcher, _pandora, _lips, _synth, _npcAppearance, _derived, _lod, _programs, _previs, new GeneratedBuilder(() => Session, _synthesis, _recipes)], _synth, AskBuildBelow, _running, _notices);
        BuildAll = ReactiveCommand.CreateFromTask(async () => { await _builders.BuildAllAsync().ConfigureAwait(true); }, canStart);
        Links = new LinkReplacer(() => Session, async step => await Act.Execute(step), _notices);
        ReplaceLinksIn = ReactiveCommand.CreateFromTask<IReadOnlyList<RecordRowViewModel>>(Links.InRowsAsync, canStart);
        ReplaceEverywhere = ReactiveCommand.CreateFromTask<RecordRowViewModel?>(Links.EverywhereAsync, canStart);
        Clear = ReactiveCommand.CreateFromTask<Func<ProjectSession, Project, ClearedEdits>>(ClearAsync, canAct);
        ClearEditsIn = ReactiveCommand.CreateFromTask<IReadOnlyList<RecordRowViewModel>>(ClearEditsAsync, canStart);
        EditLayers = ReactiveCommand.CreateFromTask<Func<Project, Project>>(EditAsync, canAct);
        _subscriptions.Add(Observable.Merge(Act.ThrownExceptions, EditLayers.ThrownExceptions, Plan.ThrownExceptions, Undo.ThrownExceptions, Redo.ThrownExceptions, CreateRecord.ThrownExceptions,
                RunRecipesFor.ThrownExceptions, RunRecipes.ThrownExceptions, BuildAll.ThrownExceptions, ReplaceLinksIn.ThrownExceptions, ReplaceEverywhere.ThrownExceptions, ClearEditsIn.ThrownExceptions, Clear.ThrownExceptions)
            .Subscribe(e => ShowProblems([ProblemText.Of(e)])));

        Layers = new LayersViewModel(() => Session, () => Session?.Project ?? Project, ChangeAsync, ActivateAsync, _changed.Select(_ => Unit.Default), _builders, records => Records?.Choose(records),
            _synthesis.AddAsync, (id, name) => Records?.FilterToLayer(id, name), ShowEditsAsync,
            canStart.CombineLatest(BuildAll.IsExecuting, (start, building) => start && !building), _bodySlide, _pgPatcher, _pandora, _lod, _programs, ShowHealthOfAsync, _npcAppearance, _derived, _lips, _synth, _previs);
        CarryOut = ReactiveCommand.CreateFromTask<Contract.Health.FindingAction>(new Health.FindingActions(Layers, () => Records, RunRecipesOn, Act, ShowProblems, machine, npcs => Workspaces?.Of<PatchStudio.ViewModels.Workspaces.NpcWorkspace>()?.ShowFaceGen(npcs)).CarryOutAsync, canStart);
        Health = new Health.HealthViewModel(
            this.WhenAnyValue(p => p.Session).Merge(_changed.Select(_ => Session)).Merge(_rebuilt.Select(_ => Session)), action => CarryOut.Execute(action).ToTask(), actions => Act.Execute(actions).ToTask(), canStart, machine, _builders.States, CompareRecord);
        _subscriptions.Add(Health.WhenAnyValue(h => h.Layers).Subscribe(Layers.ShowHealth));
        // a change the Editor makes to the selection, which stays listed through it
        ReactiveCommand<T, Unit> Editing<T>(Func<T, Task> change)
        {
            var command = ReactiveCommand.CreateFromTask<T>(asked =>
            {
                Records?.KeepSelected();
                return change(asked);
            }, canAct);
            _subscriptions.Add(command);
            _subscriptions.Add(command.ThrownExceptions.Subscribe(e => ShowProblems([ProblemText.Of(e)])));
            return command;
        }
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
                    _runtimeWork.OnNext(w is null ? null : new BusyWork(w.What, w.Done, Timed: w.Timed));
                }
            });
            _session = Task.Run(() => ProjectSession.Open(modlist.Open().Source, project, path, patchers, progress, options with { MeshSiblings = MeshSiblingsText.Words, Modlist = modlist.Id, Tools = ToolOf, OutsideRuns = OutsideRunsOf, BodySlideBuilds = PatchStudio.BodySlide.OutsideBuilds.Of, LodAsRun = LodAsRun, FieldNames = FieldNames.Of }, working));
            var queries = new ProjectQueries(Open);
            _queries = queries;
            Opened = _session.ContinueWith(EndOpening, TaskScheduler.FromCurrentSynchronizationContext());
            Records = new RecordListViewModel(queries.ReadAsync, queries.ListedAsync, SlotNames.For(game), BipedSlotGroups.For(game), queries.StacksAsync, step => Act.Run(step), queries.Filters(options.MeshShape), canAct, filters)
            {
                Clears = records => Session is { } open ? ProjectEdits.Clear(open.Project, open.LayerOrder, records) : null,
            };
            Inspector = new InspectorViewModel();
            Compare = new CompareViewModel();
            _subscriptions.Add(Records.Compare.WhereNotNull().Subscribe(row => Compare.Open.Run(new Workspaces.RecordSubject(row.Kind, row.Record, queries))));
            _subscriptions.Add(_changed.Select(_ => Session).Merge(_rebuilt.Select(_ => Session)).WhereNotNull().Subscribe(Compare.Follow));
            // opening first, then runtime frameworks' work, then work the user started, then a change being applied, then a run of builds between its
            // steps, then the record list reading its records; within a run of builds its steps stop the whole run
            Busy = new BusyOverlay(Observable.CombineLatest(
                this.WhenAnyValue(p => p.OpenWork), _runtimeWork, _working.Shown, _changes.Changing, _running.Shown, Records.WhenAnyValue(r => r.Status),
                (opening, runtime, suggesting, changing, running, reading) =>
                    opening ?? runtime ?? Within(running, suggesting ?? changing) ?? (reading is null ? null : new BusyWork(reading, null))));
            _subscriptions.Add(Busy);
            var icons = new IconFiles(queries.MovieAsync, queries.SvgAsync);
            Previews = new PreviewsViewModel(icons);
            var linked = new Orbit();
            Panels = new ModelPanels(new Dictionary<string, Func<ISubjectPanel>>(StringComparer.Ordinal)
            {
                ["Model"] = () => new ModelViewModel(queries.TextureAsync, path =>
                {
                    Texture!.Open(path);
                    ShowPanel.Run("Texture");
                }),
                ["Mesh3D"] = () => new Mesh3DViewModel(options.MeshShape, previewSex, linked),
                ["Texture"] = () => new TextureViewerViewModel(queries.FullTextureAsync),
            });
            SelectionTraits = new TraitsTab(Strings.EditorTitle, Open, Records.WhenAnyValue(r => r.SelectedRows)
                .Merge(_changed.Select(_ => Records.SelectedRows))
                .Merge(_rebuilt.Where(t => Holds(t, Records.SelectedRows)).Select(_ => Records.SelectedRows))
                .Throttle(TimeSpan.FromMilliseconds(100))
                .Select(TraitsTarget.Of), Editing<IReadOnlyList<ProjectAction>>(StepAsync), Editing<Func<ProjectSession, IReadOnlyList<ProjectAction>>>(PlannedAsync), icons, ShowProblems, _folds, presets, syncsOn,
                Editing<Func<ProjectSession, Project, ClearedEdits>>(ClearAsync));
            // at once, as the tab hears of the records only once they settle
            _subscriptions.Add(Records.WhenAnyValue(r => r.SelectedRows).Subscribe(rows => SelectionTraits.Leave(TraitsTarget.Of(rows))));
            _presets = presets;
            _icons = icons;
            CurrentTraits = SelectionTraits;
            var references = new ReferenceQueries(Open);
            References = new ReferencesViewModel(references.RowsAsync, ChangeReferencesAsync, references.BasesAsync, KeepReferences);
            _subscriptions.Add(References);
            _subscriptions.Add(Observable.Switch(this.WhenAnyValue(p => p.CurrentTraits).Select(tab => tab?.ShownTargets ?? Observable.Return(new TraitsTarget([]))))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(References.Show));
            _subscriptions.Add(Records.KeepTraits.Subscribe(rows => Keep(new TraitsTarget(rows))));
            _subscriptions.Add(_changed.Select(r => r?.Changed).Merge(_rebuilt).Subscribe(Relist));
            _subscriptions.Add(Records.NewRecord.Subscribe(kind => CreateRecord.Run(new NewRecordRequest(kind, []))));
            _subscriptions.Add(Records.NewLocation.Subscribe(rows => CreateRecord.Run(new NewRecordRequest(Session!.Records.Kind(RecordLinks.Takes(RecordLink.Location)!), rows))));
            _subscriptions.Add(Records.CreateOutfits.Subscribe(rows => CreateOutfits.Run(rows)));
            _subscriptions.Add(Records.AddToLootLists.Subscribe(rows => AddToLootLists.Run(rows)));
            _subscriptions.Add(Records.RunRecipes.Subscribe(rows => RunRecipesFor.Run(rows)));
            _subscriptions.Add(Records.ReplaceLinks.Subscribe(rows => ReplaceLinksIn.Run(rows)));
            _subscriptions.Add(Records.ReplaceEverywhere.Subscribe(row => ReplaceEverywhere.Run(row)));
            _subscriptions.Add(Records.DeleteRecords.Subscribe(rows =>
                Act.Run([.. rows.Select(r => r.Record.FormKey).Where(k => k.ModKey == ProjectRecords.Plugin).Distinct().Select(k => new RemoveRecord(k))])));
            _subscriptions.Add(Records.ClearEdits.Subscribe(rows => ClearEditsIn.Run(rows)));
            _outfits = new OutfitWorkspace(queries, async change => await EditLayers.Execute(change), _bodySlide.CustomizeAsync, ReadOnly, () => BodySlideCache);
            _npcs = new NpcWorkspace(
                queries, async change => await EditLayers.Execute(change), AskChooseFaces, AskFaceFrom, (sources, shown) => new EditsViewModel(Open, sources, shown, Act, ShowProblems) { OffersTraits = false }, ReadOnly);
            Workspaces = new WorkspaceSwitch(
            [
                _outfits,
                _npcs,
                new RecordWorkspace(Records, SelectionTraits, queries, _changed.Select(r => r?.Changed).Merge(_rebuilt).Where(Touches).Select(_ => Unit.Default)),
            ]);
            var focuses = Workspaces.Focuses.Where(_ => !_moving).Publish();
            _subscriptions.Add(focuses.Subscribe(subject =>
            {
                Inspector.Show(subject);
                Previews!.Show(subject);
            }));
            // a project change leaves models and textures be unless the subject looks otherwise for it
            _subscriptions.Add(focuses.DistinctUntilChanged(subject => (subject?.Key, subject?.Look, _moves)).Subscribe(Panels.Focus));
            _subscriptions.Add(focuses.Connect());
        }
        _leftOff = new LeftOffKeeper(this, leftOff);
    }

    public LayoutLibrary Layouts { get; }

    /// <summary>The project as it stands, actions included.</summary>
    public Project Project
    {
        get => Session?.Project ?? field;
        private init;
    }

    /// <summary>The project's folder.</summary>
    public string Path { get; }

    public bool ReadOnly { get; }

    public string? ModlistName { get; }

    public string? Error { get; }

    /// <summary>The open project; null while it opens or when its modlist cannot be read.</summary>
    public ProjectSession? Session
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Ends once opening has, with a <see cref="Session"/> unless it failed, the project closed first or the modlist cannot be read.</summary>
    public Task Opened { get; } = Task.CompletedTask;

    /// <summary>What opening the project is doing and how much of it is done, while it is.</summary>
    public BusyWork? OpenWork => Opening is { } stage ? new BusyWork(OpenStages.Text(stage), OpenStages.Done(stage)) : null;

    // the step opening is at; null once the session has opened or failed to
    private OpenStage? Opening
    {
        get;
        set
        {
            field = value;
            this.RaisePropertyChanged(nameof(OpenWork));
        }
    }

    /// <summary>What went wrong in what was just done.</summary>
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

    /// <summary>Whether closing the project loses anything: changes not saved, or typed and not set yet.</summary>
    public bool HasUnsaved => IsDirty || (!ReadOnly && TraitsTabs.Any(t => t.HasTyped));

    /// <summary>Sets what is typed in every Traits tab, and waits for the changes asked for.</summary>
    /// <returns>Why any of it was refused, which stays in its field.</returns>
    public async Task<IReadOnlyList<Exception>> SetTypedAsync()
    {
        if (_disposed || ReadOnly)
        {
            return [];
        }
        List<Exception> refused = [];
        foreach (var tab in TraitsTabs.Where(t => t.HasTyped).ToList())
        {
            refused.AddRange(await tab.SetTypedAsync().ConfigureAwait(true));
        }
        if (!_disposed)
        {
            await _changes.InTurnAsync(() => Task.CompletedTask).ConfigureAwait(true);
        }
        return refused;
    }

    /// <summary>Whether work goes on that closing the project stops.</summary>
    public bool IsWorking => _working.IsGoing || _running.IsGoing;

    /// <summary>Whether a change asked for is not in the project yet.</summary>
    public bool IsChanging => _changes.IsChanging;

    /// <summary>Stops the work going on, and waits until it has ended.</summary>
    public Task StopWorkAsync() => Task.WhenAll(_running.StopAsync(), _working.StopAsync());

    /// <summary>Waits until every change asked for is in the project or has failed.</summary>
    public Task ChangedAsync() => _changes.EmptyAsync();

    private IEnumerable<TraitsTab> TraitsTabs => SelectionTraits is { } selection ? _kept.Prepend(selection) : _kept;

    /// <summary>What the window and prompts call the project.</summary>
    public string DisplayName => Project.Name;

    /// <summary>Renames the project, and gives its targets' files their names and its plugins their lower-range setting, and sets what the editor reads and
    /// whether builds keep data, as one undo step; what they kept is deleted once they are not to.</summary>
    /// <param name="name">The project's name.</param>
    /// <param name="outputs">The name each target's file takes, by writer ID; a target not listed takes the project's name.</param>
    /// <param name="lowerRange">Whether created records may take IDs from 001; null for the game and header's rule.</param>
    /// <param name="pluginsOnly">Whether the modlist's installed framework rule files are left unread.</param>
    /// <param name="outfitPrefix">What the editor IDs of outfits created from proposals start with.</param>
    /// <param name="cacheBuildData">Whether builds of its layers keep what their next build can use.</param>
    public async Task ApplySettingsAsync(string name, IReadOnlyDictionary<string, string> outputs, bool? lowerRange, bool pluginsOnly, string outfitPrefix, bool cacheBuildData)
    {
        await ChangeAsync((s, p) =>
        {
            s.Rename(name);
            var replay = s.Edit(
                project => project with { OutputNames = outputs, LowerRange = lowerRange, PluginsOnly = pluginsOnly, OutfitPrefix = outfitPrefix, CacheBuildData = cacheBuildData }, p);
            if (!cacheBuildData)
            {
                s.DropBuildData(s.Project);
            }
            return replay;
        }).ConfigureAwait(true);
        this.RaisePropertyChanged(nameof(DisplayName));
    }

    /// <summary>The project as last saved, what changes are measured against.</summary>
    public Project Saved { get; private set; }

    /// <summary>Whether the folder was written by a newer version, which keeps the project read only whatever it is bound to.</summary>
    public bool NewerVersion { get; }

    /// <summary>The ID of the modlist the project is bound to here; null when none is.</summary>
    public Guid? ModlistId { get; }

    /// <summary>Once the project opens on its new modlist, says once how many records it names are missing and how many layers' types no
    /// installed patcher writes.</summary>
    public async Task SummarizeRebindAsync()
    {
        await Opened.ConfigureAwait(true);
        if (Session is not { } session)
        {
            return;
        }
        var now = session.Now;
        var missing = now.Replay.Problems.OfType<Core.Patching.RecordGone>().Count();
        var untargeted = now.Project.Layers.Count(l => session.Writers.All(w => w.Info.Id != l.Target));
        await _notices.TellAsync(new NoticeList(
            Strings.RebindTitle, Formats.Format(Formats.RebindSummary, ModlistName, missing, untargeted), Rows: [])).ConfigureAwait(true);
    }

    /// <summary>Records that the project as it was saved is what the file holds; still unsaved when it changed since.</summary>
    public void MarkSaved(Project saved)
    {
        Saved = saved;
        IsDirty = Session is { } session ? !session.SameAs(saved) : !ReferenceEquals(Project, saved);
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

    /// <summary>The layouts the View menu offers to load, as last read.</summary>
    public IReadOnlyList<LayoutEntry> LayoutMenu
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Reads the layouts again, as the menu offering them opens.</summary>
    public void ReadLayoutMenu() => LayoutMenu = Layouts.Entries();

    /// <summary>Asks the view to bring a panel to the front by id, reopening it if closed.</summary>
    public ReactiveCommand<string, string> ShowPanel { get; } = ReactiveCommand.Create<string, string>(id => id);

    /// <summary>Asks the view to save its panel layout under a name, before the caller goes on.</summary>
    public Interaction<string, Unit> SaveLayout { get; } = new();

    /// <summary>Records actions as one undo step and replays the project.</summary>
    public ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> Act { get; }

    /// <summary>Makes the project what the change leaves, as one undo step.</summary>
    public ReactiveCommand<Func<Project, Project>, Unit> EditLayers { get; }

    /// <summary>Records as one undo step the actions a plan works out from the project as every change asked before it leaves it.</summary>
    public ReactiveCommand<Func<ProjectSession, IReadOnlyList<ProjectAction>>, Unit> Plan { get; }

    public ReactiveCommand<Unit, Unit> Undo { get; }

    /// <summary>Asks for a record of the project's own and creates it, with any cells given in it, then selects it where its type is listed.</summary>
    public ReactiveCommand<NewRecordRequest, Unit> CreateRecord { get; }

    /// <summary>Proposes outfits from the armors and makes those the user takes, as one undo step.</summary>
    public ReactiveCommand<IReadOnlyList<RecordRowViewModel>, Unit> CreateOutfits { get; }

    /// <summary>Puts the items in a new leveled list and adds it to the broad loot lists the user ticks, as one undo step.</summary>
    public ReactiveCommand<IReadOnlyList<RecordRowViewModel>, Unit> AddToLootLists { get; }

    /// <summary>
    /// Asks which run type to run on the records and how, then applies what it picks as one undo step; clashing picks are left, with an offer
    /// to flag their records.
    /// </summary>
    public ReactiveCommand<IReadOnlyList<RecordRowViewModel>, Unit> RunRecipesFor { get; }

    /// <summary>As <see cref="RunRecipesFor"/>, on every record of each listed type the picked run type suggests for.</summary>
    public ReactiveCommand<Unit, Unit> RunRecipes { get; }

    /// <summary>Opens the Health Checks window at the findings about a layer.</summary>
    /// <param name="layer">The layer's ID.</param>
    public Task ShowHealthOfAsync(string layer) => Health.Open.Execute(layer).ToTask();

    /// <summary>What the health checks found.</summary>
    public Health.HealthViewModel Health { get; }

    /// <summary>Carries out the fix a health finding offers.</summary>
    public ReactiveCommand<Contract.Health.FindingAction, Unit> CarryOut { get; }

    /// <summary>Runs one Recipe type, by its ID, on the records alone into a new layer, as a health finding's fix asks.</summary>
    public ReactiveCommand<(string Type, IReadOnlyList<FormKey> Records), Unit> RunRecipesOn { get; }

    /// <summary>Builds every enabled layer that needs it, but programs the user drives, the lowest first, each once, stopping at one a build leaves as it was.</summary>
    public ReactiveCommand<Unit, Unit> BuildAll { get; }

    /// <summary>Asks, before a run, about the layers below it that need building.</summary>
    public Interaction<Tools.BuildBelow, bool?> AskBuildBelow { get; } = new();

    /// <summary>Asks which Recipes to run and how: true to run them.</summary>
    public Interaction<RunRecipesViewModel, bool> AskRunRecipes { get; } = new();

    /// <summary>Asks which Trait groups a pass of a run's follow-ons reaches to apply: false to drop the run.</summary>
    public Interaction<FollowOnsViewModel, bool> AskFollowOns { get; } = new();

    // a DynDOLOD layer's settings over the preset of the DynDOLOD set up
    private Contract.Projects.LodSettings? LodAsRun(Contract.Projects.LodSettings settings) => DynDolod.Find()?.Preset().Under(settings);

    // what programs run outside PatchStudio last ran with, from their outputs in the modlist
    private static IReadOnlyList<Contract.OutsideRun> OutsideRunsOf(Core.Modlists.GameData data) =>
        global::PatchStudio.Pandora.PandoraOutputs.LastRun(data) is { } pandora ? [pandora] : [];

    // the program that made a layer: the version it would run at now, null when that cannot be told, and its earlier outputs
    private LayerTool ToolOf(LayerRun run) => ToolGenerator.ToolOf(run.Generator) switch
    {
        Contract.Projects.ToolKind.PgPatcher => new(_ => PgPatcher.Version(), (_, data, _) => global::PatchStudio.PgPatcher.MeshPatcher.Earlier.In(data)),
        Contract.Projects.ToolKind.DynDolod => new(_ => DynDolod.Find()?.Version(), (_, data, _) => global::PatchStudio.DynDolod.LodMaker.Earlier.In(data)),
        Contract.Projects.ToolKind.XLodGen => new(_ => DynDolod.FindTerrain()?.Version()),
        Contract.Projects.ToolKind.GrassCache => new(_ => DynDolod.FindGrass()?.Version(), (_, data, _) => global::PatchStudio.DynDolod.GrassMaker.Earlier.In(data)),
        Contract.Projects.ToolKind.EasyLodF4 => new(_ => global::PatchStudio.DynDolod.EasyLodF4Maker.Version, (_, data, _) => global::PatchStudio.DynDolod.EasyLodF4Maker.Earlier.In(data)),
        Contract.Projects.ToolKind.Lodlite => new(_ => global::PatchStudio.DynDolod.LodliteMaker.Version, (_, data, _) => global::PatchStudio.DynDolod.LodliteMaker.Earlier.In(data)),
        Contract.Projects.ToolKind.Custom => new(r => Programs.Of(r)?.Version()),
        Contract.Projects.ToolKind.Previsibine => new(_ => global::PatchStudio.Previsibine.PrevisTool.Current),
        Contract.Projects.ToolKind.Pandora => new(_ => global::PatchStudio.Pandora.BehaviorPatcher.Version, (_, data, _) => global::PatchStudio.Pandora.PandoraOutputs.Earlier.In(data)),
        _ => new(
            r => global::PatchStudio.Synthesis.SynthesisLayers.CurrentVersion(r, SynthesisCache),
            (r, data, runs) => SynthesisConfigs.For(data.Source) is { } synthesis
                ? global::PatchStudio.Synthesis.SynthesisOutputs.Earlier(r, data, runs, global::PatchStudio.Synthesis.SynthesisPipeline.Groups(synthesis, data.Source.Release))
                : []),
    };

    // read again after each change while shown, so the list follows the layer
    private async Task ShowEditsAsync(string layer, string name)
    {
        if (_session is null)
        {
            return;
        }
        var source = EditsSource.Layer(layer);
        var sources = _changed.Select(_ => source).Merge(_rebuilt.Select(_ => source)).StartWith(source);
        using var edits = new EditsViewModel(Open, sources, Observable.Return(true), Act, ShowProblems) { OffersTraits = false };
        await ShowLayerEdits.Handle(new LayerEdits(name, edits)).ConfigureAwait(true);
    }

    /// <summary>Says which programs Synthesis needs are missing: true to go on with what is there.</summary>
    public Interaction<Synthesis.SynthesisToolsViewModel, bool> AskSynthesisTools { get; } = new();

    /// <summary>Asks which Synthesis patcher to run.</summary>
    public Interaction<Synthesis.SynthesisPickerViewModel, bool> AskSynthesisPatcher { get; } = new();

    /// <summary>Asks for a Synthesis patcher's settings.</summary>
    public Interaction<Synthesis.SynthesisSettingsViewModel, bool> AskSynthesisSettings { get; } = new();

    /// <summary>Asks whether to build a Synthesis patcher from a source the user never let one be built from on this computer.</summary>
    public Interaction<Confirmation, bool> AskSynthesisSource { get; } = new();

    /// <summary>Asks whether to run a Synthesis patcher that can write to disk itself.</summary>
    public Interaction<Confirmation, bool> AskSynthesisWrites { get; } = new();

    /// <summary>Asks for a program that was not found; null when the user does not go on.</summary>
    public Interaction<Tools.ToolProgramViewModel, string?> AskProgram { get; } = new();

    /// <summary>Downloads programs; for tests to give their own.</summary>
    internal PatchStudio.Tools.ToolDownloads Downloads { get; set; } = new(Http, PatchStudio.Tools.ToolDownloads.Root);

    /// <summary>Asks which behavior patches a Pandora layer applies: true to use them.</summary>
    public Interaction<Pandora.PandoraViewModel, bool> AskBehaviors { get; } = new();

    /// <summary>Asks which cells a previs layer builds: true to build them.</summary>
    public Interaction<Previsibine.PrevisViewModel, bool> AskPrevis { get; } = new();

    /// <summary>Where previs runs' folders are made; for tests to keep their own.</summary>
    internal string PrevisCache { get; set; } = Previsibine.PrevisRunner.DefaultCache;

    /// <summary>Asks which fields a Restored Fields layer gives back: true to use them.</summary>
    public Interaction<RestoredFields.RestoredFieldsViewModel, bool> AskRestoredFields { get; } = new();

    /// <summary>Asks which mods' voice files a LipGenerator layer makes lip data for: true to use them.</summary>
    public Interaction<LipSync.LipViewModel, bool> AskLips { get; } = new();

    /// <summary>What LipGenerator runs with.</summary>
    internal LipSync.LipSetup Lips { get; set; } = new();

    /// <summary>Asks which silent lines an xVASynth layer makes voice files for, and with which voices: true to use them.</summary>
    public Interaction<VoiceSynth.SynthViewModel, bool> AskSynth { get; } = new();

    /// <summary>What xVASynth runs with.</summary>
    internal VoiceSynth.SynthSetup Synth { get; set; } = new();

    /// <summary>Where Pandora's runs' folders are made.</summary>
    internal string PandoraCache { get; set; } = System.IO.Path.Combine(Core.Caching.CacheFolder.Root, "tools");

    /// <summary>What PGPatcher layers ask the user.</summary>
    public PgPatcher.PgPatcherQuestions AskPgPatcher { get; }

    /// <summary>What DynDOLOD, xLODGen and grass cache layers ask the user.</summary>
    public DynDolod.LodQuestions AskDynDolod { get; }

    /// <summary>What DynDOLOD, xLODGen and FasterNGIO run with.</summary>
    internal DynDolod.LodSetup DynDolod { get; set; }

    /// <summary>Finds Synthesis's settings for the modlist.</summary>
    internal Synthesis.SynthesisConfigs SynthesisConfigs { get; set; }

    /// <summary>What the user let Synthesis patchers be built from, and which programs of others' projects they let run.</summary>
    internal TrustedSources Trusted { get; set; } = new();

    /// <summary>What running the user's programs asks the user.</summary>
    public CustomPrograms.ProgramQuestions AskPrograms { get; } = new();

    /// <summary>The user's programs, and what they run with.</summary>
    internal CustomPrograms.ProgramSetup Programs { get; set; } = new(() => [], _ => { });

    /// <summary>Finds the mod built files go into.</summary>
    public Tools.BuiltModFolder BuiltMod { get; }

    /// <summary>What PGPatcher runs with.</summary>
    internal PgPatcher.PgPatcherSetup PgPatcher { get; set; } = new();

    /// <summary>Where runs that build outfits are; for tests to keep their own.</summary>
    internal string BodySlideCache { get; set; } = BodySlide.BodySlideRunner.DefaultCache;

    /// <summary>Runs tools into the project's layers.</summary>
    internal Tools.ToolLayers ToolLayers { get; }

    /// <summary>Where Synthesis keeps checkouts, builds and runs; for tests to keep their own.</summary>
    internal string SynthesisCache { get; set; } = Synthesis.SynthesisRunner.DefaultCache;

    /// <summary>Finds the programs Synthesis needs; for tests to give their own.</summary>
    internal Func<PatchStudio.Synthesis.PatcherTools> SynthesisTools { get; set; } = PatchStudio.Synthesis.PatcherTools.Find;

    /// <summary>Reads Synthesis's registry of patchers; for tests to hand their own.</summary>
    internal Func<CancellationToken, Task<IReadOnlyList<PatchStudio.Synthesis.RegistryPatcher>>> SynthesisRegistryAsync { get; set; } = SynthesisRegistryDefault;

    private static readonly System.Net.Http.HttpClient Http = new();

    // the registry, read once a day; none when it cannot be read
    private static async Task<IReadOnlyList<PatchStudio.Synthesis.RegistryPatcher>> SynthesisRegistryDefault(CancellationToken cancel)
    {
        try
        {
            return await PatchStudio.Synthesis.SynthesisRegistry.LoadAsync(
                System.IO.Path.Combine(Core.Caching.CacheFolder.Root, "synthesis", "registry.json"), Http, cancel).ConfigureAwait(false);
        }
        catch (Exception e) when (e is System.Net.Http.HttpRequestException or IOException or System.Text.Json.JsonException or TaskCanceledException)
        {
            return [];
        }
    }

    /// <summary>Asks the user what a new record is called and links to: true to create it.</summary>
    public Interaction<NewRecordViewModel, bool> AskNewRecord { get; } = new();

    public Interaction<Proposals.CreateOutfitsViewModel, bool> AskCreateOutfits { get; } = new();

    public Interaction<Placement.AddToLootListsViewModel, bool> AskAddToLootLists { get; } = new();

    /// <summary>Asks which layer a change the active layer cannot hold goes into: true to go on.</summary>
    public Interaction<LayerOfferViewModel, bool> AskLayer { get; } = new();

    /// <summary>Shows the Edits one layer makes until closed.</summary>
    public Interaction<LayerEdits, Unit> ShowLayerEdits { get; } = new();

    /// <summary>Shows what a Recipe run did; true to flag the records whose suggestions clashed Suspect.</summary>
    public Interaction<RecipeRunResult, bool> ShowRunResult { get; } = new();

    /// <summary>Shows what a run left to know about, such as the meshes it could not read or the Traits a framework gives that it left in place.</summary>
    public Interaction<NoticeList, Unit> ShowNotice { get; } = new();

    /// <summary>Replaces forms in the links records hold.</summary>
    public LinkReplacer Links { get; }

    /// <summary>Asks for a form the rows link to and what replaces it.</summary>
    public ReactiveCommand<IReadOnlyList<RecordRowViewModel>, Unit> ReplaceLinksIn { get; }

    /// <summary>Asks what replaces the row's record in the records linking to it.</summary>
    public ReactiveCommand<RecordRowViewModel?, Unit> ReplaceEverywhere { get; }

    /// <summary>Takes the rows' records out of the rules of every enabled layer made by hand that names them, as one undo step, once
    /// <see cref="AskClearEdits"/> agrees when layers made by a run keep their Edits.</summary>
    public ReactiveCommand<IReadOnlyList<RecordRowViewModel>, Unit> ClearEditsIn { get; }

    /// <summary>Takes back what is worked out from the project, as one undo step, asking as <see cref="ClearEditsIn"/> does.</summary>
    private ReactiveCommand<Func<ProjectSession, Project, ClearedEdits>, Unit> Clear { get; }

    /// <summary>Asks whether to clear the Edits that can be while layers made by a run keep theirs: true to go on.</summary>
    internal Interaction<Confirmation, bool> AskClearEdits { get; } = new();

    public ReactiveCommand<Unit, Unit> Redo { get; }

    /// <summary>The record list; null when the modlist cannot be read.</summary>
    public RecordListViewModel? Records { get; }

    /// <summary>The project's layers by section, read only until the project's modlist opens.</summary>
    public LayersViewModel Layers { get; }

    /// <summary>The selected record's fields; null when the modlist cannot be read.</summary>
    public InspectorViewModel? Inspector { get; }

    /// <summary>A record's versions side by side, in a window of their own.</summary>
    public CompareViewModel? Compare { get; }

    /// <summary>Work the window is shaded for; null without a modlist.</summary>
    public BusyOverlay? Busy
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether no work holds up the window, so the user can start more.</summary>
    public IObservable<bool> Idle => this.WhenAnyValue(p => p.Busy!.Working).Select(w => !w);

    /// <summary>How mods show the selected record; null when the modlist cannot be read.</summary>
    public PreviewsViewModel? Previews { get; }

    /// <summary>The meshes and textures of the selected record; null when the modlist cannot be read.</summary>
    public ModelViewModel? Model => Panels?.For("Model") as ModelViewModel;

    /// <summary>The selected record drawn in 3D; null when the modlist cannot be read.</summary>
    public Mesh3DViewModel? Mesh3D => Panels?.For("Mesh3D") as Mesh3DViewModel;

    /// <summary>One of the selected record's textures at full size; null when the modlist cannot be read.</summary>
    public TextureViewerViewModel? Texture => Panels?.For("Texture") as TextureViewerViewModel;

    /// <summary>The panels of models, meshes and textures, the first of each kind and any more opened.</summary>
    public ModelPanels? Panels { get; }

    /// <summary>Lists the presets to pick from in the Traits tab shown.</summary>
    public ReactiveCommand<Unit, Unit> OpenPresets => field ??= ReactiveCommand.Create(() =>
    {
        if ((CurrentTraits ?? SelectionTraits)?.Traits.Presets is { } presets)
        {
            presets.IsOpen = true;
        }
    });

    /// <summary>Asks for another panel of a kind, by the kind's panel ID.</summary>
    public ReactiveCommand<string, string> NewPanel { get; } = ReactiveCommand.Create<string, string>(kind => kind);

    /// <summary>The workspaces the active layer picks from; null when the modlist cannot be read.</summary>
    public WorkspaceSwitch? Workspaces { get; }

    /// <summary>The Traits for the selected records; null when the modlist cannot be read.</summary>
    public TraitsViewModel? Traits => SelectionTraits?.Traits;

    /// <summary>The tab of Traits that follows the selection; null when the modlist cannot be read.</summary>
    public TraitsTab? SelectionTraits { get; }

    /// <summary>The live Traits tab's records, as Traits or as rules.</summary>
    public TraitsDocumentViewModel? Document => SelectionTraits?.Document;

    /// <summary>The placed references of the base objects the current Traits tab shows; null when the modlist cannot be read.</summary>
    public ReferencesViewModel? References { get; }

    /// <summary>The Traits tab in front: a kept one, or the selection's, which setting null picks; set by the view.</summary>
    public TraitsTab? CurrentTraits
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? SelectionTraits);
    }

    /// <summary>Asks the view to bring a Traits tab to the front.</summary>
    public ReactiveCommand<TraitsTab, TraitsTab> ShowTraits { get; } = ReactiveCommand.Create<TraitsTab, TraitsTab>(tab => tab);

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
        if (_disposed)
        {
            return;
        }
        Session?.KeepRecordTypes();
        _leftOff.Dispose();
        _disposed = true;
        _subscriptions.Dispose();
        Health.Dispose();
        _hearing.Dispose();
        _changed.Dispose();
        _rebuilt.Dispose();
        _runtimeWork.Dispose();
        _changes.Dispose();
        var stopped = StopWorkAsync();
        _working.Dispose();
        _running.Dispose();
        SelectionTraits?.Dispose();
        foreach (var tab in _kept)
        {
            tab.Dispose();
        }
        Inspector?.Dispose();
        Compare?.Dispose();
        Previews?.Dispose();
        Panels?.Dispose();
        Records?.Dispose();
        _outfits?.Dispose();
        _npcs?.Dispose();
        Layers.Dispose();
        var session = Session;
        // gigabytes may go
        _ = Task.Run(async () =>
        {
            // a run stopping still reads the layers' files
            await stopped.ConfigureAwait(false);
            session?.Close();
            _files.Dispose();
        });
    }

    [SuppressMessage("Design", "CA1031", Justification = "The session is open whatever filling the views does; a failure there is shown, not left in an unobserved task")]
    private void EndOpening(Task<ProjectSession> opened)
    {
        if (_disposed)
        {
            if (opened.IsCompletedSuccessfully)
            {
                opened.Result.Close();
            }
            return;
        }
        Opening = null;
        if (opened.IsFaulted)
        {
            ShowProblems([ProblemText.Of(opened.Exception.GetBaseException())]);
            return;
        }
        var session = opened.Result;
        Hear(session);
        try
        {
            Layers.Refresh();
            Records?.Offer([Core.Records.RecordKinds.All(Strings.RecordTypesAll), .. session.Records.Kinds]);
            Records?.OfferFrameworks(session.Frameworks);
            Refresh(session.Now);
            _ = _leftOff.RestoreAsync(session);
        }
        catch (Exception e)
        {
            ShowProblems([ProblemText.Of(e)]);
        }
    }

    private Task<ProjectSession> Open() => _session!;

    private void RefreshLayers()
    {
        if (!_disposed)
        {
            Layers.Refresh();
        }
    }

    // makes the session the one open
    private void Hear(ProjectSession session)
    {
        Session = session;
        _awaitingFrameworks = session.FrameworksPending ? null : [];
        _hearing.Disposable = new CompositeDisposable(
            Observable.FromEventPattern(h => session.Rebuilt += h, h => session.Rebuilt -= h)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(_ => Rebuilt(session)),
            Observable.FromEventPattern(h => session.Kept += h, h => session.Kept -= h)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(_ => KeptOutsideUndo(session)));
    }

    // a run of Recipes reads records alone
    private async Task<bool> FollowPluginsAsync()
    {
        using var cancel = _working.Begin();
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        void Say(string? text) => _working.OnNext(text is null ? null : new BusyWork(text, null, stop));
        try
        {
            return await _watch.FollowPluginsAsync(new Tools.ToolWork(Say, cancel.Token)).ConfigureAwait(true) && !cancel.IsCancellationRequested;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        finally
        {
            Say(null);
        }
    }

    // puts the session opened on the modlist read again in place of this one, between changes; every change made meanwhile goes with it
    private async Task TakeAsync(ModlistSwitch found)
    {
        var taken = false;
        try
        {
            await _changes.InTurnAsync(async () =>
            {
                var before = Session!;
                await Task.Run(() => before.HandOver(found.Next)).ConfigureAwait(true);
                if (_disposed)
                {
                    return;
                }
                taken = true;
                _session = Task.FromResult(found.Next);
                Hear(found.Next);
                await MoveViewsAsync(found.Next).ConfigureAwait(true);
            }).ConfigureAwait(true);
        }
        finally
        {
            if (!taken)
            {
                found.Next.Close();
            }
        }
        if (!taken)
        {
            throw new OperationCanceledException();
        }
    }

    // every view shows what it did, as the modlist read again has it; nothing read of the one before stays shown or held
    [SuppressMessage("Design", "CA1031", Justification = "The project is on the modlist read again whatever filling the views does; a failure there is shown")]
    private async Task MoveViewsAsync(ProjectSession session)
    {
        _moving = true;
        try
        {
            Layers.Refresh();
            Refresh(session.Now);
            if (Records is not { } records)
            {
                return;
            }
            records.OfferFrameworks(session.Frameworks);
            await Workspaces!.MoveAsync().ConfigureAwait(true);
            var focused = Workspaces.Current.Focused;
            Inspector!.Move(focused);
            Compare!.Follow(session);
            Previews!.Move(focused);
            var showing = Panels!.Showing;
            Panels.Move(await Task.Run(() => showing.Select(s => s.In(session)).OfType<ISubject>().ToDictionary(s => s.Key)).ConfigureAwait(true));
            foreach (var tab in _kept.ToList())
            {
                if (tab.Kept is var (type, kept))
                {
                    tab.Move(new TraitsTarget(await LeftOffRestore.RowsAsync(records, session, type, kept).ConfigureAwait(true)));
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            ShowProblems([ProblemText.Of(e)]);
        }
        finally
        {
            _moves++;
            _moving = false;
        }
    }

    private Task ClearEditsAsync(IReadOnlyList<RecordRowViewModel> rows)
    {
        IReadOnlyList<FormKey> records = [.. rows.Select(r => r.Record.FormKey)];
        return ClearAsync((session, project) => ProjectEdits.Clear(project, session.LayerOrder, records));
    }

    // Execute runs a command whatever its canExecute says
    private async Task ClearAsync(Func<ProjectSession, Project, ClearedEdits> clear)
    {
        if (Session is not { } open)
        {
            return;
        }
        var cleared = await Task.Run(() => clear(open, open.Project)).ConfigureAwait(true);
        if (cleared is { Taken.Count: 0, Kept.Count: > 0 } && ClearEditsText.Nothing(cleared) is { } nothing)
        {
            ShowProblems([nothing]);
            return;
        }
        if (cleared.Taken.Count == 0 || (ClearEditsText.Keeping(cleared) is { } keeping && !await AskClearEdits.AskAsync(keeping).ConfigureAwait(true)))
        {
            return;
        }
        await ChangeAsync((s, p) => s.Edit(project => clear(s, project).Apply(project), p)).ConfigureAwait(true);
    }

    private Task StepAsync(IReadOnlyList<ProjectAction> step) => ChangeAsync((s, p) => s.Do(step, p));

    private Task PlannedAsync(Func<ProjectSession, IReadOnlyList<ProjectAction>> plan) => ChangeAsync((s, p) => plan(s) is { Count: > 0 } step ? s.Do(step, p) : s.Replay);

    private Task ChangeAsync(Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult> change)
    {
        if (_disposed)
        {
            return Task.CompletedTask;
        }
        if (ReadOnly)
        {
            ShowProblems([Strings.ProjectReadOnly]);
            return Task.CompletedTask;
        }
        return OfferingAsync(change);
    }

    /// <summary>Puts what a run gave in place of a generated layer's content, then shows which records that gained, lost and changed and takes that
    /// step back unless the user keeps it, or a step was done since.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="step">What the run gave.</param>
    /// <param name="filesChanged">Whether the run changed files on disk, which taking the step back leaves changed.</param>
    /// <returns>Whether the new content was kept.</returns>
    private async Task<bool> RerunIntoAsync(string layer, GeneratedStep step, bool filesChanged = false)
    {
        if (Session is null)
        {
            return false;
        }
        ReplayResult? before = null, after = null;
        await ChangeAsync((s, p) =>
        {
            before = s.Replay;
            return after = s.Rerun(layer, step, p);
        }).ConfigureAwait(true);
        if (before is null || after is null || ReferenceEquals(before, after) || Session is not { LatestStep: { } rerun } session)
        {
            return false;
        }
        var change = LayerChange.Of(before, after, layer);
        var name = session.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Name ?? layer;
        var intro = filesChanged ? Formats.RerunKeepIntroFilesStay : Formats.RerunKeepIntro;
        if (!change.None)
        {
            await _notices.ShowHeldAsync().ConfigureAwait(true);
        }
        if (change.None || await AskRerunKeep.AskAsync(new Confirmation(
                Strings.RerunKeepTitle, Formats.Format(intro, name, change.Gained.Count, change.Lost.Count, change.Changed.Count), Strings.RerunKeepConfirm))
            .ConfigureAwait(true))
        {
            return true;
        }
        await ChangeAsync((s, p) =>
        {
            s.UndoStep(rerun, p);
            return s.Replay;
        }).ConfigureAwait(true);
        return false;
    }

    /// <summary>Asks whether to keep what running a layer again put in it.</summary>
    public Interaction<Confirmation, bool> AskRerunKeep { get; } = new();

    /// <summary>Asks whether a mod's faces replace faces chosen otherwise: true to, false to go only where none is chosen, null for neither.</summary>
    public Interaction<Confirmation, bool?> AskChooseFaces { get; } = new();

    /// <summary>Asks which other NPC's face an NPC takes; null for none.</summary>
    public Interaction<NpcAppearance.NpcDonorPickerViewModel, Core.NpcAppearance.NpcDonor?> AskFaceFrom { get; } = new();

    /// <summary>Makes the layer the one edits go into, in a read-only project too, as it changes nothing in it.</summary>
    public Task ActivateAsync(string layer) => _disposed ? Task.CompletedTask : ApplyAsync((s, p) => s.Activate(layer, p));

    /// <summary>Makes the project what the change leaves, as one undo step.</summary>
    public Task EditAsync(Func<Project, Project> change) => ChangeAsync((s, p) => s.Edit(change, p));

    /// <summary>Puts what a run or an import gave into a new generated layer, of another type the user picks when its own cannot hold it.</summary>
    public Task GenerateAsync(GeneratedStep step) => GenerateAsync([step]);

    /// <summary>What an EasyNPC or NPC2 file's face choices come to in the modlist; null when the file is neither.</summary>
    public Task<Core.NpcAppearance.Import.NpcImported?> ReadNpcChoicesAsync(string path) => _queries?.NpcChoicesAsync(path) ?? Task.FromResult<Core.NpcAppearance.Import.NpcImported?>(null);

    /// <summary>Adds an NPC Appearance layer choosing the faces given, which becomes the active one.</summary>
    public Task AddNpcAppearanceAsync(string name, NpcFaceChoices faces) => _npcAppearance.AddAsync(name, faces);

    /// <summary>Puts what runs or imports gave into new generated layers as one undo step, each of another type the user picks when its own cannot
    /// hold it.</summary>
    public async Task GenerateAsync(IReadOnlyList<GeneratedStep> steps)
    {
        if (_disposed || steps.Count == 0)
        {
            return;
        }
        if (ReadOnly)
        {
            ShowProblems([Strings.ProjectReadOnly]);
            return;
        }
        List<GeneratedStep> going = [.. steps];
        while (true)
        {
            List<string> ids = [];
            try
            {
                await ApplyAsync((s, p) => s.Generate([.. (ids = [.. LayerOperations.NewIds(s.Project, going.Count)]).Zip(going)], p)).ConfigureAwait(true);
                return;
            }
            catch (InexpressibleStepException refused) when (refused.NewLayer && ids.Contains(refused.Layer))
            {
                var session = Session!;
                var offer = new LayerOfferViewModel(refused, session.Project, session.LayerOrder, session.Writers);
                if (offer.Options.Count == 0)
                {
                    throw;
                }
                if (!await AskLayer.Handle(offer).ConfigureAwait(true) || offer.Selected?.Target is not { } other)
                {
                    return;
                }
                var at = ids.IndexOf(refused.Layer);
                going[at] = going[at] with { Target = other.Id };
            }
        }
    }

    // a change the active layer cannot hold goes, once the user picks one, into a layer that can
    private async Task OfferingAsync(Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult> change)
    {
        try
        {
            await ApplyAsync(change).ConfigureAwait(true);
        }
        catch (InexpressibleStepException refused)
        {
            var session = Session!;
            var offer = new LayerOfferViewModel(refused, session.Project, session.LayerOrder, session.Writers);
            if (offer.Options.Count == 0)
            {
                throw;
            }
            if (!await AskLayer.Handle(offer).ConfigureAwait(true))
            {
                return;
            }
            var before = Session!.LatestStep;
            await ApplyAsync(offer.Apply).ConfigureAwait(true);
            await ApplyAsync(change).ConfigureAwait(true);
            Session!.Join(before);
        }
    }

    // what a change left is shown before the panels hear of it, applied between
    private Task ApplyAsync(Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult> change, Action? applied = null)
    {
        Exception? stuck = null;
        return _changes.ApplyAsync(() => Session!, (session, progress) =>
        {
            var replay = change(session, progress);
            try
            {
                session.BringBackBuilt();
            }
            // the change is made all the same, and the next export tries again
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                stuck = e;
            }
            return replay;
        }, (replay, now, createdChanged) =>
        {
            Refresh(now);
            if (createdChanged)
            {
                Records?.Reload();
            }
            applied?.Invoke();
            AwaitFrameworks(Session!, replay);
            _changed.OnNext(replay);
            if (stuck is not null)
            {
                ShowProblems([ProblemText.Of(stuck)]);
            }
        });
    }

    // what a change touched is read again once the frameworks read the project's layers as it left them
    private void AwaitFrameworks(ProjectSession session, ReplayResult replay)
    {
        if (session.FrameworksPending && _awaitingFrameworks is { } awaiting)
        {
            if (replay.Changed is { } changed)
            {
                awaiting.UnionWith(changed);
            }
            else
            {
                _awaitingFrameworks = null;
            }
        }
    }

    // whether the change may show the focused record otherwise: it touched the record, or a record a framework reads for the record's type
    private bool Touches(IReadOnlySet<FormKey>? touched) =>
        Records?.Selected is not { } row || Holds(touched, [row]) || Session?.FrameworksRead(row.Kind, touched) != false;

    // whether the records a change touched, null for any, take in any of the rows
    private static bool Holds(IReadOnlySet<FormKey>? touched, IReadOnlyList<RecordRowViewModel> rows) =>
        touched is null || rows.Any(r => touched.Contains(r.Record.FormKey));

    // a change reads again only the listed records it may show otherwise, and the outfits only when it may have changed one
    private void Relist(IReadOnlySet<FormKey>? touched)
    {
        if (Records is not { } records || Session is not { } session || touched is { Count: 0 })
        {
            return;
        }
        var changed = records.Kind is { } kind ? session.Relisted(kind, touched) : null;
        records.RefreshListed(changed, changed is null || changed.Any(k => session.Modlist.IsRecordType(k, "Outfit") == true));
    }

    private async Task<int> ChangeReferencesAsync(IReadOnlyList<IndexedReference> references, ManualChange change)
    {
        var session = Session!;
        var step = await Task.Run(() =>
        {
            IReadOnlyList<Contract.IRecordContext> records = [.. references.GroupBy(r => r.Kind)
                .SelectMany(g => session.Contexts(session.Records.PlacedKind(g.Key), g.Select(r => r.Summary)))];
            var now = session.Now;
            return change(records, now.Hand, session.Modlist, now.Writers);
        }).ConfigureAwait(true);
        if (step.Actions.Count > 0)
        {
            await Act.Execute(step.Actions);
        }
        return step.Skipped.Count;
    }

    private void KeepReferences(IReadOnlyList<IndexedReference> references)
    {
        foreach (var group in references.GroupBy(r => r.Kind))
        {
            var kind = Session!.Records.PlacedKind(group.Key);
            Keep(new TraitsTarget([.. group.Select(r => new RecordRowViewModel(kind, r.Summary, new Dictionary<int, string>()))]));
        }
    }

    // what is folded away in every Traits tab of the project
    private readonly Folds _folds = new();
    private readonly UserPresets? _presets;

    /// <summary>Keeps the Traits of records in a tab of their own, which follows the project's changes to them, never the selection.</summary>
    /// <param name="target">The records, a placed reference called by its FormKey when alone.</param>
    public TraitsTab Keep(TraitsTarget target)
    {
        var title = target.Rows is [var row]
            ? Session?.Records.PlacedKinds.Contains(row.Kind) == true ? row.Record.FormKey.ToString() : row.Name
            : Formats.Format(Formats.TraitsSelection, target.Rows.Count);
        TraitsTab? tab = null;
        TraitsTarget Now() => tab?.Asked ?? target;
        tab = new TraitsTab(title, Open, _changed.Select(_ => Now()).Merge(_rebuilt.Where(t => Holds(t, Now().Rows)).Select(_ => Now())).StartWith(target), Act, Plan, _icons!, ShowProblems, _folds, _presets!, _syncsOn, Clear)
        {
            Kept = target.Kind is { } kind ? (kind.Name, [.. target.Rows.Select(r => r.Record.FormKey)]) : null,
        };
        _kept.Add(tab);
        return tab;
    }

    private async Task CreateRecordAsync(NewRecordRequest request)
    {
        var session = Session!;
        var kind = request.Kind;
        var (existing, links) = await Task.Run(() => (
            session.Catalog(kind).Records,
            (IReadOnlyList<NewRecordLink>)[.. RecordHighlights.For(kind.Name).OfType<LinkHighlight>()
                .Select(h => (h.Link, Holds: RecordLinks.Takes(h.Link) is { } type ? session.Records.FindKind(type) : null))
                .Where(l => l.Holds is not null)
                .Select(l => new NewRecordLink(l.Link, session.Catalog(l.Holds!).Records))])).ConfigureAwait(true);
        var asked = new NewRecordViewModel(kind, existing, links, request.Cells.Count);
        if (!await AskNewRecord.Handle(asked).ConfigureAwait(true))
        {
            return;
        }
        // planned within the change, so the overlay covers it too
        ManualEditStep? step = null;
        FormKey created = default;
        await ChangeAsync((s, p) =>
        {
            step = request.Cells is [var cell, ..]
                ? NewLocations.Plan(s.Project, s.Modlist.Release, asked.EditorId.Trim(), asked.GivenName, asked.GivenLinks, s.Contexts(cell.Kind, request.Cells.Select(r => r.Record)), s.Hand, s.Writers)
                : new ManualEditStep(NewRecords.Plan(s.Project, s.Modlist.Release, kind.Name, asked.EditorId.Trim(), asked.GivenName, asked.GivenLinks).Actions, []);
            created = step.Actions.OfType<CreateRecord>().First().Record;
            return s.Do(step.Actions, p);
        }).ConfigureAwait(true);
        if (step?.Skipped.Count > 0)
        {
            ShowProblems([Formats.Format(Formats.EditSkipped, step.Skipped.Count)]);
        }
        Records?.Reveal(kind, created);
    }

    private async Task CreateOutfitsAsync(IReadOnlyList<RecordRowViewModel> rows)
    {
        var session = Session!;
        var (armors, outfits, lists) = (session.Records.Kind("Armor"), session.Records.Kind("Outfit"), session.Records.Kind("LeveledItem"));
        (IReadOnlyDictionary<FormKey, IReadOnlyList<OutfitProposal>> Proposals, Dictionary<FormKey, RecordSummary> Pieces, IReadOnlyList<string> Taken)? read = null;
        var whole = await WorkAsync(Strings.CreateOutfitsProposing, async _ => read = await Task.Run(() =>
        {
            var proposals = OutfitProposals.Of(session.Records, session.Modlist.ModOf, [.. rows.Select(r => r.Record)]);
            var listed = session.Catalog(armors);
            var pieces = proposals.Values.SelectMany(p => p).SelectMany(p => p.Roles.SelectMany(r => r.Alternatives).SelectMany(a => a).Append(p.Seed)).Distinct()
                .Select(listed.Find).OfType<RecordSummary>().ToDictionary(r => r.FormKey);
            session.Places.Level(armors, []);
            IReadOnlyList<string> taken = [.. session.Catalog(outfits).Records.Concat(session.Catalog(lists).Records).Select(r => r.EditorId).OfType<string>()];
            return (proposals, pieces, taken);
        }).ConfigureAwait(true)).ConfigureAwait(true);
        if (!whole || read is not { } got)
        {
            return;
        }
        using var asked = new Proposals.CreateOutfitsViewModel(
            got.Proposals, got.Pieces, got.Taken, session.Project.OutfitPrefix,
            worn => session.Places.Level(armors, [.. worn.Select(got.Pieces.GetValueOrDefault).OfType<RecordSummary>()]),
            () => new Mesh3DViewModel(false, _previewSex, new Orbit(), panel: false),
            worn => new WornTogetherSubject(armors, worn, _queries!));
        if (!await AskCreateOutfits.Handle(asked).ConfigureAwait(true))
        {
            return;
        }
        var (taken, joined) = (asked.Taken, asked.Joined);
        IReadOnlyList<FormKey> made = [];
        await ChangeAsync((s, p) =>
        {
            (made, var actions) = OutfitRecords.Plan(s.Project, s.Modlist.Release, taken, joined, asked.EditorIdOf);
            return s.Do(actions, p);
        }).ConfigureAwait(true);
        if (made is [var first, ..])
        {
            Records?.Reveal(outfits, first);
        }
    }

    private async Task AddToLootListsAsync(IReadOnlyList<RecordRowViewModel> rows)
    {
        var session = Session!;
        if (new TraitsTarget(rows).Kind is not { } kind)
        {
            return;
        }
        var lists = session.Records.Kind("LeveledItem");
        (IReadOnlyList<LootList> Broad, IReadOnlyList<RecordSummary> All)? read = null;
        var whole = await WorkAsync(Strings.AddToLootListsReading, async _ => read = await Task.Run(() => (LootLists.Of(session.Records, kind), session.Catalog(lists).Records)).ConfigureAwait(true))
            .ConfigureAwait(true);
        if (!whole || read is not { } got)
        {
            return;
        }
        var items = rows.Select(r => r.Record).ToList();
        using var asked = new Placement.AddToLootListsViewModel(got.Broad, LootSubList.Name([.. items.Select(i => i.EditorId)]), got.All.Select(l => l.EditorId).OfType<string>());
        if (!await AskAddToLootLists.Handle(asked).ConfigureAwait(true))
        {
            return;
        }
        var (editorId, level, broad) = asked.Taken;
        FormKey? made = null;
        await ChangeAsync((s, p) =>
        {
            var (record, actions) = LootSubList.Plan(s.Project, s.Modlist.Release, editorId, [.. items.Select(i => i.FormKey)], broad, level);
            made = record;
            return s.Do(actions, p);
        }).ConfigureAwait(true);
        if (made is { } list)
        {
            Records?.Reveal(lists, list);
        }
    }

    private void KeptOutsideUndo(ProjectSession session)
    {
        if (!_disposed && Session == session)
        {
            IsDirty = !session.SameAs(Saved);
        }
    }

    private void Rebuilt(ProjectSession session)
    {
        if (_disposed || Session != session)
        {
            return;
        }
        var touched = _awaitingFrameworks;
        _awaitingFrameworks = [];
        _rebuilt.OnNext(touched);
    }

    private void Refresh(SessionSnapshot now)
    {
        var replay = now.Replay;
        IsDirty = !now.Project.SameAs(Saved);
        CanUndo = now.CanUndo;
        Workspaces?.Follow(now.Active);
        CanRedo = now.CanRedo;
        var flags = now.Project.Flags;
        Records?.Mark(
            record => (replay.Traits.TryGetValue(record, out var traits) && traits.Count > 0) || replay.AllOn[record].Any(e => e.Origin.Own() is { ByHand: true }),
            record => flags.GetValueOrDefault(record),
            replay.Changed);
    }

    /// <summary>Does work with the project shaded until it ends, saying what it does, how much of it is done and how long it has left.</summary>
    /// <param name="text">What the work does.</param>
    /// <param name="work">The work, given where to report the share of it done.</param>
    /// <returns>False when the project is closing, so nothing is to follow the work.</returns>
    public async Task<bool> WorkAsync(string text, Func<IProgress<double>, Task> work)
    {
        using var run = _working.Begin();
        var running = true;
        var progress = new Progress<double>(done =>
        {
            if (running)
            {
                _working.OnNext(new BusyWork(text, done, Timed: true));
            }
        });
        _working.OnNext(new BusyWork(text, null, Timed: true));
        try
        {
            await work(progress).ConfigureAwait(true);
        }
        finally
        {
            running = false;
            _working.OnNext(null);
        }
        return !run.IsCancellationRequested;
    }

    private static BusyWork? Within(BusyWork? run, BusyWork? step) => run is null ? step : step is null ? run : step with { Cancel = run.Cancel };

    private async void CompareRecord(Contract.Health.RecordSubject record)
    {
        if (Session is { } session && _queries is { } queries
            && await Task.Run(() => session.Records.Kinds.FirstOrDefault(k => k.Name == record.RecordType) is { } kind && session.Catalog(kind).Find(record.Record) is { } found
                ? new Workspaces.RecordSubject(kind, found, queries) : null).ConfigureAwait(true) is { } subject)
        {
            Compare!.Open.Run(subject);
            return;
        }
        ShowProblems([Strings.HealthFixGone]);
    }

    private void ShowProblems(string[] problems)
    {
        var log = Log.For(ProjectLog.Category);
        if (problems.Length != Problems.Count)
        {
            log.ProblemCount(problems.Length);
        }
        foreach (var problem in problems.Except(Problems))
        {
            log.Problem(problem);
        }
        Problems = problems;
        ProblemSummary = problems.Length == 0 ? null : Formats.Format(Formats.ProjectProblems, problems.Length);
    }
}
