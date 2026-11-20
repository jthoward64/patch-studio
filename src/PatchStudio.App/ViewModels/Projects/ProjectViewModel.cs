// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core;
using PatchStudio.Core.Export;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Inspection;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>An open project: its file, its modlist, the records it shows and the Traits applied to them.</summary>
internal sealed class ProjectViewModel : ReactiveObject, IProblemList, IDisposable
{
    private readonly Task<ProjectSession>? _session;
    private readonly CompositeDisposable _subscriptions = [];
    private Project _saved;
    private bool _disposed;
    private readonly Subject<ReplayResult> _changed = new();
    private readonly BehaviorSubject<BusyWork?> _runtimeWork = new(null);
    private readonly BehaviorSubject<BusyWork?> _changing = new(null);
    private Task _lastChange = Task.CompletedTask;
    private int _changesAsked;
    private readonly BehaviorSubject<BusyWork?> _working = new(null);
    private readonly IconFiles? _icons;
    private readonly ObservableCollection<TraitsTab> _kept = [];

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
        ModlistName = modlist is null ? null : ModlistNames.Of(modlist);
        Error = modlist is null ? Strings.ModlistNotFound : null;

        var canAct = this.WhenAnyValue(p => p.Session).Select(s => s is not null && !readOnly);
        Plan = ReactiveCommand.CreateFromTask<Func<ProjectSession, IReadOnlyList<ProjectAction>>>(plan => ChangeAsync((s, p) => plan(s) is { Count: > 0 } step ? s.Do(step, p) : s.Replay), canAct);
        Act = ReactiveCommand.CreateFromTask<IReadOnlyList<ProjectAction>>(step => ChangeAsync((s, p) => s.Do(step, p)), canAct);
        var canStart = canAct.CombineLatest(Idle, (a, i) => a && i);
        Undo = ReactiveCommand.CreateFromTask(() => ChangeAsync((s, p) => s.Undo(p)), this.WhenAnyValue(p => p.CanUndo).CombineLatest(canStart, (u, a) => u && a));
        Redo = ReactiveCommand.CreateFromTask(() => ChangeAsync((s, p) => s.Redo(p)), this.WhenAnyValue(p => p.CanRedo).CombineLatest(canStart, (r, a) => r && a));
        CreateRecord = ReactiveCommand.CreateFromTask<NewRecordRequest>(CreateRecordAsync, canStart);
        AcceptSuggestionsFor = ReactiveCommand.CreateFromTask<IReadOnlyList<RecordRowViewModel>>(rows => RunAsync(rows, SuggestionAsk.Shown), canAct);
        RunRecipesFor = ReactiveCommand.CreateFromTask<IReadOnlyList<RecordRowViewModel>>(RunRecipesAsync, canAct);
        SetPluginsOnly = ReactiveCommand.CreateFromTask<bool>(SetPluginsOnlyAsync, this.WhenAnyValue(p => p.Session).Select(s => s is not null));
        _subscriptions.Add(Observable.Merge(Act.ThrownExceptions, Plan.ThrownExceptions, Undo.ThrownExceptions, Redo.ThrownExceptions, CreateRecord.ThrownExceptions,
                AcceptSuggestionsFor.ThrownExceptions, RunRecipesFor.ThrownExceptions, SetPluginsOnly.ThrownExceptions)
            .Subscribe(e => ShowProblems([ProblemText.Of(e)])));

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
            var queries = new ProjectQueries(_session);
            Opened = _session.ContinueWith(EndOpening, TaskScheduler.FromCurrentSynchronizationContext());
            Records = new RecordListViewModel(queries.ReadAsync, queries.ListedAsync, SlotNames.For(game), BipedSlotGroups.For(game), queries.StacksAsync, step => Act.Run(step), queries.Filters, canAct);
            Inspector = new InspectorViewModel(queries.InspectAsync);
            // opening first, then runtime frameworks' work, then work the user started, then a change being applied, then the record list reading its records
            Busy = new BusyOverlay(Observable.CombineLatest(
                this.WhenAnyValue(p => p.OpenWork), _runtimeWork, _working, _changing, Records.WhenAnyValue(r => r.Status),
                (opening, runtime, suggesting, changing, reading) =>
                    opening ?? runtime ?? suggesting ?? changing ?? (reading is null ? null : new BusyWork(reading, null))));
            _subscriptions.Add(Busy);
            var icons = new IconFiles(queries.MovieAsync, queries.SvgAsync);
            Previews = new PreviewsViewModel(queries.PreviewAsync, icons);
            Model = new ModelViewModel(queries.ModelsAsync, queries.TextureAsync, path =>
            {
                Texture!.Open(path);
                ShowPanel.Run("Texture");
            });
            Mesh3D = new Mesh3DViewModel(queries.MeshFilesAsync, queries.DrawAsync, queries.BodyFilesAsync, options.Coverage ? queries.RaysAsync : null, previewSex);
            Texture = new TextureViewerViewModel(queries.ModelsAsync, queries.FullTextureAsync);
            SelectionTraits = new TraitsTab(Strings.EditorTitle, _session, Records.WhenAnyValue(r => r.SelectedRows)
                .Merge(_changed.Select(_ => Records.SelectedRows))
                .Throttle(TimeSpan.FromMilliseconds(100))
                .Select(rows => new TraitsTarget(rows)), Act, Plan, icons, ShowProblems);
            _icons = icons;
            CurrentTraits = SelectionTraits;
            References = new ReferencesViewModel(ReferenceRowsAsync, ChangeReferencesAsync, BasesAsync, KeepReferences);
            _subscriptions.Add(References);
            _subscriptions.Add(Observable.Switch(this.WhenAnyValue(p => p.CurrentTraits).Select(tab => tab?.ShownTargets ?? Observable.Return(new TraitsTarget([]))))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(References.Show));
            _subscriptions.Add(Records.KeepTraits.Subscribe(rows =>
                Keep(new TraitsTarget(rows), rows is [var row] ? row.Name : Formats.Format(Formats.TraitsSelection, rows.Count))));
            _subscriptions.Add(_changed.Subscribe(Relist));
            _subscriptions.Add(Records.NewRecord.Subscribe(kind => CreateRecord.Run(new NewRecordRequest(kind, []))));
            _subscriptions.Add(Records.NewLocation.Subscribe(rows => CreateRecord.Run(new NewRecordRequest(Session!.Records.Kind(RecordLinks.Takes(RecordLink.Location)!), rows))));
            _subscriptions.Add(Records.AcceptSuggestions.Subscribe(rows => AcceptSuggestionsFor.Run(rows)));
            _subscriptions.Add(Records.RunRecipes.Subscribe(rows => RunRecipesFor.Run(rows)));
            _subscriptions.Add(Records.WhenAnyValue(r => r.Selected)
                .Merge(_changed.Select(_ => Records.Selected))
                .WhereNotNull()
                .Subscribe(row =>
                {
                    Inspector.Show(row.Kind, row.Record);
                    Previews!.Show(row.Kind, row.Record);
                }));
            // models and textures come from the load order alone, so project changes leave them be
            _subscriptions.Add(Records.WhenAnyValue(r => r.Selected)
                .WhereNotNull()
                .DistinctUntilChanged(row => (row.Kind, row.Record.FormKey))
                .Subscribe(row =>
                {
                    Model!.Show(row.Kind, row.Record);
                    Mesh3D!.Show(row.Kind, row.Record);
                    Texture!.Show(row.Kind, row.Record);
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

    /// <summary>Ends once opening has, with the session; null when it failed, the project closed first or the modlist cannot be read.</summary>
    public Task<ProjectSession?> Opened { get; } = Task.FromResult<ProjectSession?>(null);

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

    /// <summary>Traits, Recipes or records the project names that are gone, rule lines not reproduced, and failures.</summary>
    public IReadOnlyList<ProblemRowViewModel> Problems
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

    /// <summary>Whether the editor reads only plugins, leaving installed framework configs unread; saved with the project.</summary>
    public bool PluginsOnly => Session?.PluginsOnly ?? false;

    /// <summary>Sets <see cref="PluginsOnly"/>, reading the frameworks' files when turned off.</summary>
    public ReactiveCommand<bool, Unit> SetPluginsOnly { get; }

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
        IsDirty = !Session.SameAs(_saved);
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

    /// <summary>Records as one undo step the actions a plan works out from the project as every change asked before it leaves it.</summary>
    public ReactiveCommand<Func<ProjectSession, IReadOnlyList<ProjectAction>>, Unit> Plan { get; }

    public ReactiveCommand<Unit, Unit> Undo { get; }

    /// <summary>Asks for a record of the project's own and creates it, with any cells given in it, then selects it where its type is listed.</summary>
    public ReactiveCommand<NewRecordRequest, Unit> CreateRecord { get; }

    /// <summary>Accepts the always-on suggestions for the records, and what follows from them, as one undo step; clashing ones are left, with an offer to flag their records.</summary>
    public ReactiveCommand<IReadOnlyList<RecordRowViewModel>, Unit> AcceptSuggestionsFor { get; }

    /// <summary>Asks which Recipes to run on the records and how, then applies what they pick as <see cref="AcceptSuggestionsFor"/> does.</summary>
    public ReactiveCommand<IReadOnlyList<RecordRowViewModel>, Unit> RunRecipesFor { get; }

    /// <summary>Asks which Recipes to run and how: true to run them.</summary>
    public Interaction<RunRecipesViewModel, bool> AskRunRecipes { get; } = new();

    /// <summary>Asks the user what a new record is called and links to: true to create it.</summary>
    public Interaction<NewRecordViewModel, bool> AskNewRecord { get; } = new();

    /// <summary>Shows what the wand left out for clashing; true to flag those records Suspect.</summary>
    public Interaction<IReadOnlyList<string>, bool> AskFlagClashes { get; } = new();

    /// <summary>Shows what a run left to know about, such as the meshes it could not read or the Traits a framework gives that it left in place.</summary>
    public Interaction<NoticeList, Unit> ShowNotice { get; } = new();

    public ReactiveCommand<Unit, Unit> Redo { get; }

    /// <summary>The record list; null when the modlist cannot be read.</summary>
    public RecordListViewModel? Records { get; }

    /// <summary>The selected record's fields; null when the modlist cannot be read.</summary>
    public InspectorViewModel? Inspector { get; }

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
    public ModelViewModel? Model { get; }

    /// <summary>The selected record drawn in 3D; null when the modlist cannot be read.</summary>
    public Mesh3DViewModel? Mesh3D { get; }

    /// <summary>One of the selected record's textures at full size; null when the modlist cannot be read.</summary>
    public TextureViewerViewModel? Texture { get; }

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
        _working.Dispose();
        SelectionTraits?.Dispose();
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

    [SuppressMessage("Design", "CA1031", Justification = "The session is open whatever filling the views does; a failure there is shown, not left in an unobserved task")]
    private ProjectSession? EndOpening(Task<ProjectSession> opened)
    {
        if (_disposed)
        {
            return null;
        }
        Opening = null;
        if (opened.IsFaulted)
        {
            ShowProblems([ProblemText.Of(opened.Exception.GetBaseException())]);
            return null;
        }
        Session = opened.Result;
        try
        {
            Records?.Offer(Session.Records.Kinds);
            Records?.OfferFrameworks(Session.Frameworks);
            Refresh(Session.Replay);
        }
        catch (Exception e)
        {
            ShowProblems([ProblemText.Of(e)]);
        }
        return Session;
    }

    // Execute runs a command whatever its canExecute says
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
        return ApplyAsync(Session!, change);
    }

    // a read-only project still chooses what it reads
    private async Task SetPluginsOnlyAsync(bool pluginsOnly)
    {
        if (_disposed || Session is not { } session || session.PluginsOnly == pluginsOnly)
        {
            return;
        }
        await ApplyAsync(
            session,
            (s, _) =>
            {
                s.PluginsOnly = pluginsOnly;
                return s.Replay;
            },
            () =>
            {
                Records?.OfferFrameworks(session.Frameworks);
                this.RaisePropertyChanged(nameof(PluginsOnly));
            }).ConfigureAwait(true);
    }

    // changes run one at a time in the order asked, the project held from the first asked until the last is shown
    private Task ApplyAsync(ProjectSession session, Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult> change, Action? applied = null)
    {
        _changesAsked++;
        _changing.OnNext(new BusyWork(Strings.UpdatingProject, null));
        return _lastChange = AfterAsync(_lastChange);

        async Task AfterAsync(Task previous)
        {
            try
            {
                await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
                if (!_disposed)
                {
                    await RunChangeAsync(session, change, applied).ConfigureAwait(true);
                }
            }
            finally
            {
                if (--_changesAsked == 0 && !_disposed)
                {
                    _changing.OnNext(null);
                }
            }
        }
    }

    // runs a change off the UI thread, then shows what it left; applied runs before the panels hear of it
    private async Task RunChangeAsync(ProjectSession session, Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult> change, Action? applied)
    {
        var created = session.Created;
        ReplayResult replay;
        var running = true;
        var progress = new Progress<ChangeProgress>(p =>
        {
            if (running && !_disposed)
            {
                _changing.OnNext(ChangeWork(p));
            }
        });
        try
        {
            replay = await Task.Run(() => change(session, progress)).ConfigureAwait(true);
        }
        finally
        {
            running = false;
        }
        if (_disposed)
        {
            return;
        }
        Refresh(replay);
        if (!created.SetEquals(session.Created))
        {
            Records?.Reload();
        }
        applied?.Invoke();
        _changed.OnNext(replay);
    }

    // a change reads again only the listed records it may show otherwise, and the outfits only when it may have changed one
    private void Relist(ReplayResult replay)
    {
        if (Records is not { } records || Session is not { } session)
        {
            return;
        }
        var changed = records.Kind is { } kind ? session.Relisted(kind, replay) : null;
        records.RefreshListed(changed, changed is null || changed.Any(k => session.Modlist.IsRecordType(k, "Outfit") == true));
    }

    private static BusyWork ChangeWork(ChangeProgress progress) => new(
        progress.Stage switch
        {
            ChangeStage.Resolving => Strings.WorkingOutRules,
            ChangeStage.Replaying => Strings.UpdatingProject,
            _ => throw new UnreachableException(),
        },
        progress.Done);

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
            IReadOnlyList<RecordRowViewModel> rows = [.. group.Select(r => new RecordRowViewModel(kind, r.Summary, new Dictionary<int, string>()))];
            Keep(new TraitsTarget(rows), rows is [var row] ? row.Record.FormKey.ToString() : Formats.Format(Formats.TraitsSelection, rows.Count));
        }
    }

    // a kept tab follows the project's changes to its records, never the selection
    private void Keep(TraitsTarget target, string title) =>
        _kept.Add(new TraitsTab(title, _session!, _changed.Select(_ => target).StartWith(target), Act, Plan, _icons!, ShowProblems));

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
            created = ProjectRecords.Next(s.Actions);
            step = request.Cells is [var cell, ..]
                ? NewLocations.Plan(s.Actions, asked.EditorId.Trim(), asked.GivenName, asked.GivenLinks, s.Contexts(cell.Kind, request.Cells.Select(r => r.Record)), s.Replay, s.Writers)
                : new ManualEditStep(NewRecords.Plan(s.Actions, kind.Name, asked.EditorId.Trim(), asked.GivenName, asked.GivenLinks).Actions, []);
            return s.Do(step.Actions, p);
        }).ConfigureAwait(true);
        if (step?.Skipped.Count > 0)
        {
            ShowProblems([Formats.Format(Formats.EditSkipped, step.Skipped.Count)]);
        }
        Records?.Reveal(kind, created);
    }

    private void Refresh(ReplayResult replay)
    {
        var session = Session!;
        IsDirty = !session.SameAs(_saved);
        CanUndo = session.CanUndo;
        CanRedo = session.CanRedo;
        var lines = new RuleLines(session.Modlist);
        ShowProblems(
        [
            .. session.Patchers.Failures.Select(f => new ProblemRowViewModel(Formats.Format(Formats.PatchersFailed, f.Patcher.Name, ProblemText.Of(f.Error)))),
            .. session.BaselineProblems.SelectMany(p => p.Problems.Select(line => new ProblemRowViewModel(Formats.Format(Formats.BaselineProblems, p.Layer, line)))),
            .. replay.Problems.Select(p => ProblemRows.Of(p, lines.Of, session.Modlist.Data.LoosePath)),
        ]);
        Records?.Mark(
            record => (replay.Traits.TryGetValue(record, out var traits) && traits.Count > 0) || replay.EditsOn[record].Any(e => e.Origin is ProjectOrigin { ByHand: true }),
            record => replay.Flags.GetValueOrDefault(record),
            replay.Changed);
    }

    /// <summary>Does work with the project shaded until it ends, saying what it does and how much of it is done.</summary>
    /// <param name="text">What the work does.</param>
    /// <param name="work">The work, given where to report the share of it done.</param>
    public async Task WorkAsync(string text, Func<IProgress<double>, Task> work)
    {
        var running = true;
        var progress = new Progress<double>(done =>
        {
            if (running && !_disposed)
            {
                _working.OnNext(new BusyWork(text, done));
            }
        });
        _working.OnNext(new BusyWork(text, null));
        try
        {
            await work(progress).ConfigureAwait(true);
        }
        finally
        {
            running = false;
            if (!_disposed)
            {
                _working.OnNext(null);
            }
        }
    }

    private async Task RunRecipesAsync(IReadOnlyList<RecordRowViewModel> rows)
    {
        if (rows.Count == 0 || Session is not { } session)
        {
            return;
        }
        var asked = new RunRecipesViewModel(session.Patchers, rows.Count);
        if (await AskRunRecipes.Handle(asked).ConfigureAwait(true))
        {
            await RunAsync(rows, asked.Ask).ConfigureAwait(true);
        }
    }

    private async Task RunAsync(IReadOnlyList<RecordRowViewModel> rows, Func<PatcherSessions, SuggestionAsk> ask)
    {
        if (rows is not [{ Kind: var kind }, ..])
        {
            return;
        }
        var session = Session!;
        using var cancel = new CancellationTokenSource();
        using var stop = ReactiveCommand.Create(cancel.Cancel);
        var (shown, finished) = (-1, false);
        // shown about once a percent; records finish on many threads, so a count can arrive after a larger one or after the run
        var step = Math.Max(1, rows.Count / 100);
        void Show(int done)
        {
            if (!finished && !_disposed && (shown < 0 || done >= shown + step || (done == rows.Count && done > shown)))
            {
                shown = done;
                _working.OnNext(new BusyWork(Formats.Format(Formats.ApplyingSuggestions, done, rows.Count), (double)done / rows.Count, stop));
            }
        }
        Show(0);
        var progress = new Progress<int>(Show);
        RecipeRun run;
        List<(FormKey Record, Problem Problem)> problems;
        try
        {
            (run, problems) = await Task.Run(() =>
            {
                var records = session.Contexts(kind, rows.Select(r => r.Record));
                var run = session.RunRecipes(records, ask(session.Patchers), progress, cancel.Token);
                // asked before the change, as coverage keeps its problems for the project as it stands
                List<(FormKey, Problem)> found = [.. records.SelectMany(r => (session.Modlist.Coverage?.Problems(r) ?? []).Select(p => (r.FormKey, p)))];
                return (run, found);
            }, cancel.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            finished = true;
            if (!_disposed)
            {
                _working.OnNext(null);
            }
        }
        if (_disposed)
        {
            return;
        }
        if (RecipeRuns.Actions([run]) is { Count: > 0 } accepting)
        {
            await ChangeAsync((s, p) => s.Do(accepting, p)).ConfigureAwait(true);
        }
        var names = rows.ToDictionary(r => r.Record.FormKey, r => r.Name);
        var clashing = run.Suggestions.Where(s => s.Clash is not null && string.CompareOrdinal(s.Trait.QualifiedName, s.Clash) < 0)
            .SelectMany(s => s.Records.Select(r => (Record: r, Line: Formats.Format(Formats.SuggestionsLeftClashing, names[r], s.Trait.Trait.Info.DisplayName,
                session.Patchers.FindTrait(s.Clash!)?.Trait.Info.DisplayName ?? s.Clash))))
            .ToArray();
        if (clashing.Length > 0 && await AskFlagClashes.Handle([.. clashing.Select(c => c.Line)]).ConfigureAwait(true))
        {
            await ChangeAsync((s, p) => s.Do([new SetFlag(FlagKind.Suspect, [.. clashing.Select(c => c.Record).Distinct()])], p)).ConfigureAwait(true);
        }
        if (problems.Count > 0)
        {
            await ShowNotice.Handle(new NoticeList(
                Strings.SuggestionProblemsTitle, Strings.SuggestionProblemsIntro,
                [.. problems.Select(p => Formats.Format(Formats.SuggestionProblem, names[p.Record], ProblemText.Of(p.Problem)))])).ConfigureAwait(true);
        }
        if (run.Kept is { Count: > 0 } kept)
        {
            await ShowNotice.Handle(new NoticeList(
                Strings.RecipesKeptTitle, Strings.RecipesKeptIntro,
                [.. kept.Select(k => Formats.Format(Formats.RecipesKept, names[k.Record], k.Trait.Trait.Info.DisplayName, string.Join(", ", k.Frameworks)))])).ConfigureAwait(true);
        }
    }

    private void ShowProblems(string[] problems) => ShowProblems([.. problems.Select(text => new ProblemRowViewModel(text))]);

    private void ShowProblems(ProblemRowViewModel[] problems)
    {
        var log = Log.For(ProjectLog.Category);
        if (problems.Length != Problems.Count)
        {
            log.ProblemCount(problems.Length);
        }
        foreach (var problem in problems.Select(p => p.Text).Except(Problems.Select(p => p.Text)))
        {
            log.Problem(problem);
        }
        Problems = problems;
        ProblemSummary = problems.Length == 0 ? null : Formats.Format(Formats.ProjectProblems, problems.Length);
    }
}
