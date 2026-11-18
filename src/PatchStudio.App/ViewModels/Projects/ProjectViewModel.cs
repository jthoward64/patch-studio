// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Coverage;
using PatchStudio.Core.Assets.Swf;
using PatchStudio.Core.Export;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Modlists;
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
    private readonly Task<ProjectSession>? _session;
    private readonly CompositeDisposable _subscriptions = [];
    private Project _saved;
    private bool _disposed;
    private readonly Subject<Unit> _changed = new();
    private readonly ConcurrentDictionary<(string Path, int Size), Task<DdsImage?>> _thumbnails = [];
    private readonly ConcurrentDictionary<(string Path, int Size), Task<DdsImage?>> _textures = [];
    private readonly ConcurrentDictionary<string, Task<SwfMovie?>> _movies = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="path">The project file, if saved.</param>
    /// <param name="project">The project as loaded.</param>
    /// <param name="readOnly">The file is from a newer version and cannot be saved.</param>
    /// <param name="library">The modlists.</param>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="layouts">The panel layouts the view lays the project out with.</param>
    /// <param name="previewSex">Whose mesh the 3D preview draws first, read as each record is shown.</param>
    public ProjectViewModel(string? path, Project project, bool readOnly, ModlistLibrary library, IReadOnlyList<IPatcher> patchers, LayoutLibrary layouts, Func<MaleFemaleGender> previewSex)
    {
        Layouts = layouts;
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
        _subscriptions.Add(Observable.Merge(Act.ThrownExceptions, Undo.ThrownExceptions, Redo.ThrownExceptions).Subscribe(e => ShowProblems([e.Message])));

        if (modlist?.Source.ReadGame() is { } game)
        {
            Status = Strings.OpeningPatchers;
            _session = Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), project, patchers));
            _session.ContinueWith(Opened, TaskScheduler.FromCurrentSynchronizationContext());
            var kinds = RecordKinds.For(game);
            Records = new RecordListViewModel(kinds, kinds.FirstOrDefault(k => k.Name == "Armor"), ReadAsync, SameMeshesAsync, OutfitsAsync, SlotsAsync, BipedSlotNames.For(game), BipedSlotGroups.For(game), step => Act.Execute(step).Subscribe());
            Inspector = new InspectorViewModel(InspectAsync);
            var icons = new IconFiles(MovieAsync, SvgAsync);
            Previews = new PreviewsViewModel(PreviewAsync, icons);
            Model = new ModelViewModel(ModelsAsync, TextureAsync);
            Mesh3D = new Mesh3DViewModel(MeshFilesAsync, DrawAsync, BodyFilesAsync, RaysAsync, previewSex);
            Texture = new TextureViewerViewModel(ModelsAsync, FullTextureAsync);
            Traits = new TraitsViewModel(step => Act.Execute(step).Subscribe(), icons, new RecordFieldsViewModel(ManualAsync, ClearEditsAsync));
            _subscriptions.Add(_changed.Subscribe(_ => Records.RefreshSlots()));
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
            var selections = Records.WhenAnyValue(r => r.SelectedRows)
                .Merge(_changed.Select(_ => Records.SelectedRows))
                .Throttle(TimeSpan.FromMilliseconds(100))
                .Publish()
                .RefCount();
            // suggestions can take seconds on records not seen before, so the Traits show without waiting for them
            _subscriptions.Add(Observable.Switch(selections
                    .Select(rows => Observable.FromAsync(() => SelectionAsync(Records.Kind, rows)).Select(s => (Selection: s, rows.Count))))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(s => Traits.Show(s.Selection, s.Count), e => ShowProblems([e.Message])));
            _subscriptions.Add(Observable.Switch(selections.Select(rows => Observable.FromAsync(() => SuggestionsAsync(Records.Kind, rows))))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(s => Traits.ShowSuggestions(s.Records, s.Suggestions), e => ShowProblems([e.Message])));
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

    /// <summary>What is happening, while something is.</summary>
    public string? Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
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

    public ReactiveCommand<Unit, Unit> Redo { get; }

    /// <summary>The record list; null when the modlist cannot be read.</summary>
    public RecordListViewModel? Records { get; }

    /// <summary>The selected record's fields; null when the modlist cannot be read.</summary>
    public InspectorViewModel? Inspector { get; }

    /// <summary>How mods show the selected record; null when the modlist cannot be read.</summary>
    public PreviewsViewModel? Previews { get; }

    /// <summary>The meshes and textures of the selected record; null when the modlist cannot be read.</summary>
    public ModelViewModel? Model { get; }

    /// <summary>The selected record drawn in 3D; null when the modlist cannot be read.</summary>
    public Mesh3DViewModel? Mesh3D { get; }

    /// <summary>One of the selected record's textures at full size; null when the modlist cannot be read.</summary>
    public TextureViewerViewModel? Texture { get; }

    /// <summary>The Traits for the selected records; null when the modlist cannot be read.</summary>
    public TraitsViewModel? Traits { get; }

    public void Dispose()
    {
        _disposed = true;
        _subscriptions.Dispose();
        _changed.Dispose();
        Traits?.Dispose();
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
        Status = null;
        if (opened.IsFaulted)
        {
            ShowProblems([opened.Exception.GetBaseException().Message]);
            return;
        }
        Session = opened.Result;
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
        var replay = await Task.Run(() => change(session)).ConfigureAwait(true);
        if (_disposed)
        {
            return;
        }
        Refresh(replay);
        _changed.OnNext(Unit.Default);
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
        var manual = replay.Edits.Where(e => e.Origin is ManualOrigin).Select(e => e.Edit.Target).ToHashSet();
        Records?.Mark(record => Changes(session, replay, manual, record), record => replay.Flags.GetValueOrDefault(record));
    }

    private static string? Changes(ProjectSession session, ReplayResult replay, HashSet<FormKey> manual, FormKey record)
    {
        var applied = replay.Traits.TryGetValue(record, out var traits) ? traits.Keys : [];
        var names = applied.Select(t => session.Patchers.FindTrait(t)?.Trait.Info.DisplayName ?? t);
        if (manual.Contains(record))
        {
            names = names.Append(Strings.EditsLayer);
        }
        var joined = string.Join(", ", names);
        return joined.Length == 0 ? null : joined;
    }

    private async Task<int> ManualAsync(ManualChange change)
    {
        var (session, kind, rows) = (Session!, Records!.Kind!, Records.SelectedRows);
        var step = await Task.Run(() => change(session.Contexts(kind, rows.Select(r => r.Record)), session.Replay, session.Writers)).ConfigureAwait(true);
        if (step.Actions.Count > 0)
        {
            await Act.Execute(step.Actions);
        }
        return step.Skipped;
    }

    private async Task ClearEditsAsync()
    {
        var records = Records!.SelectedRows.Select(r => r.Record.FormKey).ToHashSet();
        await Act.Execute(ManualEdits.Clear(Session!.Replay, records));
    }

    private void ShowProblems(string[] problems)
    {
        Problems = problems;
        ProblemSummary = problems.Length == 0 ? null : Formats.Format(Formats.ProjectProblems, problems.Length);
    }

    private async Task<TraitSelection> SelectionAsync(RecordKind? kind, IReadOnlyList<RecordRowViewModel> rows)
    {
        if (kind is null || rows.Count == 0 || _session is null)
        {
            return TraitSelection.None;
        }
        var session = await _session.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var records = session.Contexts(kind, rows.Select(r => r.Record));
            var replay = session.Replay;
            return new TraitSelection(
                TraitStates.For(session.Patchers, replay, records, session.Modlist, session.Baseline), session.Patchers.Layouts, records,
                ManualEdits.State(records, replay, session.Modlist.Release));
        }).ConfigureAwait(false);
    }

    private async Task<(IReadOnlyList<FormKey> Records, IReadOnlyList<SuggestionState> Suggestions)> SuggestionsAsync(
        RecordKind? kind, IReadOnlyList<RecordRowViewModel> rows)
    {
        if (kind is null || rows.Count == 0 || _session is null)
        {
            return ([], []);
        }
        var session = await _session.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var replay = session.Replay;
            var records = session.Contexts(kind, rows.Select(r => r.Record));
            return ((IReadOnlyList<FormKey>)[.. records.Select(r => r.FormKey)],
                SuggestionStates.For(session.Patchers, replay, TraitStates.Effective(replay, records, session.Modlist, session.Baseline)));
        }).ConfigureAwait(false);
    }

    private async Task<InspectedRecord> InspectAsync(RecordKind kind, RecordSummary record)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            session.Contexts(kind, [record]);
            return RecordInspector.Read(
                session.Records.Data, kind, record, session.Layers(record.FormKey, Strings.RuntimeLayer, Strings.EditsLayer), session.Modlist.KeywordEditorId);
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

    private async Task<IReadOnlyList<ShownPreview>> PreviewAsync(RecordKind kind, RecordSummary record)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            session.Contexts(kind, [record]);
            return session.Previews(record.FormKey);
        }).ConfigureAwait(false);
    }

    private async Task<IReadOnlySet<FormKey>> SameMeshesAsync(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => SameMeshes.As(session.Records, kind, records)).ConfigureAwait(false);
    }

    private async Task<IReadOnlyDictionary<FormKey, IReadOnlySet<int>?>> SlotsAsync(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => session.EffectiveSlots(kind, records)).ConfigureAwait(false);
    }

    private async Task<RecordCatalog> ReadAsync(RecordKind kind)
    {
        var session = await _session!.ConfigureAwait(false);
        return await Task.Run(() => session.Records.Catalog(kind)).ConfigureAwait(false);
    }
}
