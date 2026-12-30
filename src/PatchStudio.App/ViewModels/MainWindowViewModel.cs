// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Contract;
using PatchStudio.Core;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Import;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Settings;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Export;
using PatchStudio.ViewModels.Import;
using PatchStudio.ViewModels.Modlists;
using PatchStudio.ViewModels.Patchers;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels;

internal sealed class MainWindowViewModel : ReactiveObject
{
    private readonly PatcherLoadResult _loaded;
    private readonly UserData _data;
    private readonly CoreSettings _settings;
    private readonly GuiSettings _gui;
    private readonly Health.Machine _machine;
    private readonly SavedFilters _filters;
    private readonly UserPresets _presets;
    private readonly RunSettings _runs;
    private readonly TrustedSources _sources;

    /// <param name="patchers">The installed patchers.</param>
    /// <param name="data">Where the user's modlists and settings are kept.</param>
    public MainWindowViewModel(PatcherLoadResult patchers, UserData data)
    {
        (_loaded, _data) = (patchers, data);
        _settings = CoreSettings.Load(data.Settings);
        _gui = GuiSettings.Load(data.Gui);
        _machine = Health.Machine.Of(_gui);
        _filters = SavedFilters.Load(data.Filters);
        _presets = UserPresets.Load(data.Presets);
        _runs = RunSettings.Load(data.Runs);
        _sources = TrustedSources.Load(data.Sources);
        this.WhenAnyValue(m => m.Project!.Path).Where(p => p is not null).Subscribe(path =>
        {
            _gui.LastProject = path;
            _gui.Bind(path!, Project?.ModlistId);
            _gui.Save();
            this.RaisePropertyChanged(nameof(RecentProjects));
        });
        OpenRecent = ReactiveCommand.CreateFromTask<string>(async path =>
        {
            Status = null;
            if (await ResolveUnsavedAsync().ConfigureAwait(true))
            {
                await OpenAsync(path).ConfigureAwait(true);
            }
        });
        Rebind = ReactiveCommand.CreateFromTask(Afresh(RebindAsync), this.WhenAnyValue(m => m.Project).Select(p => p is not null));
        PatcherSummary = patchers.Failed.Count == 0 ? null : Formats.Format(Formats.PatcherSummary, patchers.Loaded.Count, patchers.Failed.Count);
        // work shading the project leaves only starting, opening or closing a project
        var busy = Observable.Switch(this.WhenAnyValue(m => m.Project).Select(p => p is null ? Observable.Return<BusyOverlay?>(null) : p.WhenAnyValue(x => x.Busy)));
        var idle = Observable.Switch(busy.Select(b => b is null ? Observable.Return(true) : b.WhenAnyValue(o => o.Shown).Select(s => s is null)));
        var canWork = this.WhenAnyValue(m => m.Project!.Session).Select(s => s is not null).CombineLatest(idle, (s, i) => s && i);
        var canSave = this.WhenAnyValue(m => m.Project).Select(p => p is { ReadOnly: false }).CombineLatest(idle, (s, i) => s && i);
        OpenSettings = ReactiveCommand.CreateFromTask(ShowSettingsAsync, idle);
        About = ReactiveCommand.CreateFromTask(async () => await ShowAbout.Handle(Unit.Default).ConfigureAwait(true));
        NewProject = ReactiveCommand.CreateFromTask(Afresh(NewProjectAsync));
        OpenProject = ReactiveCommand.CreateFromTask(Afresh(OpenProjectAsync));
        ReopenLast = ReactiveCommand.CreateFromTask(ReopenLastAsync);
        SaveProject = ReactiveCommand.CreateFromTask(Afresh(SaveAsync), canSave);
        CloseProject = ReactiveCommand.CreateFromTask(Afresh(CloseProjectAsync), this.WhenAnyValue(m => m.Project).Select(p => p is not null));
        ExportProjectZip = ReactiveCommand.CreateFromTask(Afresh(ExportProjectZipAsync), this.WhenAnyValue(m => m.Project).Select(p => p is not null).CombineLatest(idle, (p, i) => p && i));
        ImportProjectZip = ReactiveCommand.CreateFromTask(Afresh(ImportProjectZipAsync));
        ImportLayersZip = ReactiveCommand.CreateFromTask(Afresh(ImportLayersZipAsync), canWork);
        Export = ReactiveCommand.CreateFromTask(Afresh(ExportAsync), canWork);
        Import = ReactiveCommand.CreateFromTask(Afresh(ImportAsync), canWork);
        ImportRuleFolder = ReactiveCommand.CreateFromTask(Afresh(ImportRuleFolderAsync), canWork);
        ImportNpcChoices = ReactiveCommand.CreateFromTask(Afresh(ImportNpcChoicesAsync), canWork);
        ReviewProblems = ReactiveCommand.CreateFromTask(async () =>
        {
            if (Project is { Problems.Count: > 0 } project)
            {
                await ShowProblems.Handle(project).ConfigureAwait(true);
            }
        });
        Observable.Merge(
                NewProject.ThrownExceptions, OpenProject.ThrownExceptions, OpenRecent.ThrownExceptions, Rebind.ThrownExceptions,
                SaveProject.ThrownExceptions, CloseProject.ThrownExceptions, ExportProjectZip.ThrownExceptions, ImportProjectZip.ThrownExceptions, ImportLayersZip.ThrownExceptions, Export.ThrownExceptions, Import.ThrownExceptions, ImportRuleFolder.ThrownExceptions, ImportNpcChoices.ThrownExceptions, ReviewProblems.ThrownExceptions, OpenSettings.ThrownExceptions, ReopenLast.ThrownExceptions, About.ThrownExceptions)
            .Subscribe(e => Status = new(ProblemText.Of(e), StatusTone.Error));
        // a finished job's tone lasts until it reads as plain or another status replaces it
        Observable.Switch(this.WhenAnyValue(m => m.Status)
                .Select(s => s is { IsDone: true } done ? Observable.Timer(DoneShown, RxSchedulers.MainThreadScheduler).Select(_ => done) : Observable.Empty<StatusMessage>()))
            .Subscribe(done => Status = done with { Tone = StatusTone.Plain });
        if (new[] { _settings.Unread, _gui.Unread, _filters.Unread, _presets.Unread, _runs.Unread }.OfType<UnreadSettings>().ToList() is { Count: > 0 } unread)
        {
            Status = new(string.Join('\n', unread.Select(u => Formats.Format(Formats.SettingsUnread, u.Path, u.KeptAs))), StatusTone.Error);
        }
        // the frameworks with rule files are listed off the UI thread once a project opens
        this.WhenAnyValue(m => m.Project!.Session)
            .Latest((s, cancel) => s is null
                ? Task.FromResult<(IReadOnlyList<PatcherManifest> Rules, IReadOnlyList<IImporter> Importers)>(([], []))
                : Task.Run(() => (s.RuleSources, (IReadOnlyList<IImporter>)[.. s.Patchers.Importers]), cancel))
            .Subscribe(found =>
            {
                if (found.Error is { } error)
                {
                    Status = new(ProblemText.Of(error), StatusTone.Error);
                }
                var (rules, importers) = found.Error is null ? found.Result : ([], []);
                var previous = ImportSources;
                ImportSources =
                [
                    new(Strings.ImportPlugin, Import),
                    .. rules.Select(p => new ImportSource(Formats.Format(Formats.ImportRules, p.Name), ReactiveCommand.CreateFromTask(Afresh(() => ImportRulesAsync(p)), canWork))),
                    .. rules.Count == 0 ? Array.Empty<ImportSource>() : [new ImportSource(Strings.ImportRuleFolder, ImportRuleFolder)],
                    .. importers.Select(i => new ImportSource(i.Info.Name + "…", ReactiveCommand.CreateFromTask(Afresh(() => ImportFromAsync(i)), canWork))),
                    new ImportSource(Strings.ImportNpcChoices, ImportNpcChoices),
                ];
                // a project's own entries listen to this window until disposed
                foreach (var own in previous.Select(s => s.Open).Where(c => c != Import && c != ImportRuleFolder && c != ImportNpcChoices))
                {
                    own.Dispose();
                }
            });
    }

    /// <summary>How many patchers loaded and failed; null when none failed.</summary>
    public string? PatcherSummary { get; }

    /// <summary>What File > Import offers: a plugin, and each patcher reading installed rule files, listed without reading them.</summary>
    public IReadOnlyList<ImportSource> ImportSources
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Asks the view to show a patcher's import dialog until it closes.</summary>
    public Interaction<PatcherImportViewModel, Unit> ShowPatcherImport { get; } = new();

    /// <summary>Asks the view to show a framework's rule import dialog until it closes.</summary>
    public Interaction<RuleImportViewModel, Unit> ShowRuleImport { get; } = new();

    /// <summary>Asks which groups of imported rules' changes to take in; null when the user takes none in.</summary>
    public Interaction<RuleGroupsViewModel, IReadOnlySet<ImportGroup>?> ChooseRuleGroups { get; } = new();

    public string Title
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "PatchStudio";

    /// <summary>The window's size as the user last left it.</summary>
    public WindowSize? WindowSize => _gui.MainWindow;

    /// <summary>Keeps the window's size for the next launch.</summary>
    public void KeepWindowSize(WindowSize size)
    {
        _gui.MainWindow = size;
        _gui.Save();
    }

    /// <summary>Lets the project go as the window closes, still the one to open at the next launch.</summary>
    public void LetGo() => Project?.Dispose();

    /// <summary>Asks the user whether to save a project's changes; null to cancel, true to save, false to discard.</summary>
    public Interaction<string, bool?> AskToSave { get; } = new();

    /// <summary>Asks the user whether saving writes over what something else has changed in the project's folder; false to save nothing.</summary>
    public Interaction<Confirmation, bool> AskOverwrite { get; } = new();

    /// <summary>Asks the user whether to repair a project folder an unexpected close left runs in before it opens; false to not open it.</summary>
    public Interaction<Unit, bool> AskRepair { get; } = new();

    /// <summary>How long a finished job keeps its tone before reading as plain.</summary>
    public static readonly TimeSpan DoneShown = TimeSpan.FromSeconds(4);

    public StatusMessage? Status
    {
        get;
        private set
        {
            var previous = field;
            this.RaiseAndSetIfChanged(ref field, value);
            if (value is not null && value.Text != previous?.Text)
            {
                Log.For(ProjectLog.Category).Status(value.Text);
            }
        }
    }

    // what the user starts, first taking down what the last thing started said
    private Func<Task> Afresh(Func<Task> run) => () =>
    {
        Status = null;
        return run();
    };

    /// <summary>Says a failure nothing else shows.</summary>
    public void ShowFailure(string text) => Status = new(text, StatusTone.Error);

    public ProjectViewModel? Project
    {
        get;
        private set
        {
            var previous = field;
            this.RaiseAndSetIfChanged(ref field, value);
            var log = Log.For(ProjectLog.Category);
            if (previous is not null && !ReferenceEquals(previous, value))
            {
                log.Closed(previous.DisplayName);
            }
            if (value is not null)
            {
                log.Shown(value.DisplayName, value.ModlistName, value.Path, value.ReadOnly);
            }
            previous?.Dispose();
            _title?.Dispose();
            _title = null;
            if (value is null)
            {
                Title = "PatchStudio";
            }
            else
            {
                _title = value.WhenAnyValue(p => p.IsDirty, p => p.DisplayName, (dirty, name) => Formats.Format(Formats.WindowTitle, Named(name, value.ModlistName), dirty ? " *" : ""))
                    .Subscribe(t => Title = t);
            }
        }
    }

    private IDisposable? _title;

    /// <summary>Asks whether to stop the work going on in a project so it can close: false to leave both as they are.</summary>
    public Interaction<Confirmation, bool> AskStopWork { get; } = new();

    /// <summary>Whether closing the project asks or waits first: for changes not saved, or not in the project yet, or for work going on.</summary>
    public bool HoldsClosing => Project is { HasUnsaved: true } or { IsChanging: true } or { IsWorking: true };

    // whether a project is being closed, asking or waiting
    private bool _resolving;

    /// <summary>Stops the work going on, and saves or discards unsaved changes, as the user chooses.</summary>
    /// <returns>False when the user cancels, or is being asked already.</returns>
    public async Task<bool> ResolveUnsavedAsync()
    {
        if (_resolving)
        {
            return false;
        }
        _resolving = true;
        try
        {
            return await StopWorkAsync().ConfigureAwait(true) && await SaveOrDiscardAsync().ConfigureAwait(true);
        }
        finally
        {
            _resolving = false;
        }
    }

    // once every change asked for is in the project; false when the user leaves the work going
    private async Task<bool> StopWorkAsync()
    {
        await _saving.ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
        if (Project is not { } project)
        {
            return true;
        }
        if (project.IsWorking)
        {
            if (!await AskStopWork.AskAsync(new Confirmation(Strings.StopWorkTitle, Formats.Format(Formats.StopWorkIntro, project.DisplayName), Strings.StopWorkConfirm)).ConfigureAwait(true))
            {
                return false;
            }
            await project.StopWorkAsync().ConfigureAwait(true);
        }
        await project.ChangedAsync().ConfigureAwait(true);
        return true;
    }

    [SuppressMessage("Design", "CA1031", Justification = "Closing the window waits on this and nothing would show a failure it threw; any failure to save is shown and the window stays open")]
    private async Task<bool> SaveOrDiscardAsync()
    {
        if (Project is not { HasUnsaved: true } project)
        {
            return true;
        }
        var answer = await AskToSave.Handle(Formats.Format(Formats.UnsavedMessage, project.DisplayName)).ConfigureAwait(true);
        Log.For(ProjectLog.Category).Unsaved(project.DisplayName, answer switch { null => "cancel", true => "save", false => "discard" });
        switch (answer)
        {
            case null:
                return false;
            case true:
                try
                {
                    await SaveAsync().ConfigureAwait(true);
                }
                catch (Exception e)
                {
                    Status = new(ProblemText.Of(e), StatusTone.Error);
                    return false;
                }
                return !project.HasUnsaved;
            default:
                return true;
        }
    }

    /// <summary>Asks the view which modlist a new project patches.</summary>
    public Interaction<ModlistPickerViewModel, Modlist?> ChooseModlist { get; } = new();

    /// <summary>Asks the view for a project folder to open.</summary>
    public Interaction<Unit, string?> PickProjectToOpen { get; } = new();

    /// <summary>Asks the view for the folder of a new project, suggesting its name; the folder need not exist.</summary>
    public Interaction<string, string?> PickNewProjectFolder { get; } = new();

    /// <summary>Asks the view where to write a project's zip, suggesting a file name.</summary>
    public Interaction<string, string?> PickProjectZipToSave { get; } = new();

    /// <summary>Asks the view for a project's zip to import.</summary>
    public Interaction<Unit, string?> PickProjectZipToOpen { get; } = new();

    /// <summary>Writes the project as it stands into one zip, to pass on.</summary>
    public ReactiveCommand<Unit, Unit> ExportProjectZip { get; }

    /// <summary>Unpacks a project's zip into a new folder and opens it there.</summary>
    public ReactiveCommand<Unit, Unit> ImportProjectZip { get; }

    /// <summary>Brings layers of a zipped project into the open one.</summary>
    public ReactiveCommand<Unit, Unit> ImportLayersZip { get; }

    /// <summary>Asks which of a zip's layers to bring in.</summary>
    public Interaction<ImportLayersViewModel, bool> AskImportLayers { get; } = new();

    /// <summary>Asks the view to show the export dialog until it closes.</summary>
    public Interaction<ExportViewModel, Unit> ShowExport { get; } = new();

    public ReactiveCommand<Unit, Unit> Export { get; }

    /// <summary>Asks the view to show the import dialog until it closes.</summary>
    public Interaction<ImportViewModel, Unit> ShowImport { get; } = new();

    /// <summary>Asks the view to list the project's problems until the list is closed.</summary>
    public Interaction<IProblemList, Unit> ShowProblems { get; } = new();

    public ReactiveCommand<Unit, Unit> ReviewProblems { get; }

    public ReactiveCommand<Unit, Unit> Import { get; }

    /// <summary>Takes in the rules of a folder laid out as a data folder, such as a patch not installed.</summary>
    public ReactiveCommand<Unit, Unit> ImportRuleFolder { get; }

    /// <summary>Picks an EasyNPC or NPC2 file and imports its face choices as a new NPC Appearance layer.</summary>
    public ReactiveCommand<Unit, Unit> ImportNpcChoices { get; }

    /// <summary>Asks the view for an EasyNPC or NPC2 file; null when cancelled.</summary>
    public Interaction<Unit, string?> PickNpcChoicesFile { get; } = new();

    /// <summary>Asks the view to show the NPC choices import dialog until it closes.</summary>
    public Interaction<NpcChoicesImportViewModel, Unit> ShowNpcChoicesImport { get; } = new();

    /// <summary>Asks for a folder to take rules in from; null when none is picked.</summary>
    public Interaction<Unit, string?> PickRuleFolder { get; } = new();

    /// <summary>Says what folder to pick for Rules From a Folder; true to go on to pick one.</summary>
    public Interaction<Unit, bool> ExplainRuleFolder { get; } = new();

    /// <summary>Asks the view to show the settings dialog until it closes.</summary>
    public Interaction<SettingsViewModel, Unit> ShowSettings { get; } = new();

    public ReactiveCommand<Unit, Unit> OpenSettings { get; }

    /// <summary>Asks the view to show the app's name, version, licence and components until closed.</summary>
    public Interaction<Unit, Unit> ShowAbout { get; } = new();

    public ReactiveCommand<Unit, Unit> About { get; }

    public ReactiveCommand<Unit, Unit> NewProject { get; }

    public ReactiveCommand<Unit, Unit> OpenProject { get; }

    /// <summary>Opens the project last opened or saved, when the user wants it reopened and it is still there.</summary>
    public ReactiveCommand<Unit, Unit> ReopenLast { get; }

    public ReactiveCommand<Unit, Unit> SaveProject { get; }

    /// <summary>The project folders opened or saved here, the latest first.</summary>
    public IReadOnlyList<string> RecentProjects => [.. _gui.Projects.Select(p => p.Path)];

    /// <summary>Opens a recent project folder once the open one's changes are saved or discarded.</summary>
    public ReactiveCommand<string, Unit> OpenRecent { get; }

    /// <summary>Binds the open project to a modlist asked for, keeping its changes, and says once what the new modlist lacks.</summary>
    public ReactiveCommand<Unit, Unit> Rebind { get; }

    /// <summary>Closes the project once its changes are saved or discarded, so the next launch opens none.</summary>
    public ReactiveCommand<Unit, Unit> CloseProject { get; }

    private Task<ModlistLibrary> LoadLibraryAsync() => Task.Run(_data.Library);

    private async Task ShowSettingsAsync()
    {
        var library = await LoadLibraryAsync().ConfigureAwait(true);
        using var modlists = new ModlistsViewModel(_data.Modlists, library.Stored, library.Discovered);
        using var settings = new SettingsViewModel([new GeneralViewModel(_gui, new CachesViewModel(CacheFolder.Root, () => Project?.Session?.ForgetKept())), .. Project is { Session: not null } open ? [new ProjectSettingsViewModel(open), new LayoutsViewModel(open)] : Array.Empty<ISettingsPage>(), modlists, new PatchersViewModel(_loaded, _settings, Project?.Session?.Patchers)]);
        await ShowSettings.Handle(settings).ConfigureAwait(true);
    }

    private async Task NewProjectAsync()
    {
        if (!await ResolveUnsavedAsync().ConfigureAwait(true))
        {
            return;
        }
        var library = await LoadLibraryAsync().ConfigureAwait(true);
        var picker = new ModlistPickerViewModel(library, _data.Modlists);
        if (await ChooseModlist.Handle(picker).ConfigureAwait(true) is not { } modlist
            || await PickNewProjectFolder.Handle(Core.Export.FileNames.Safe(ModlistNames.Of(modlist))).ConfigureAwait(true) is not { } folder)
        {
            return;
        }
        var modlistName = ModlistNames.Of(modlist);
        var identity = modlist.Source.ReadGame() is { } game ? ModlistIdentity.Of(modlist, game, modlistName) : null;
        var created = Core.Projects.Project.New(Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)), identity);
        await Task.Run(() => ProjectFolder.Create(folder, created)).ConfigureAwait(true);
        Log.For(ProjectLog.Category).Created(modlistName, picker.ImportFromGame);
        var project = Show(folder, created, readOnly: false, modlist, saved: created);
        if (picker.ImportFromGame)
        {
            await TakeInRulesAsync(project).ConfigureAwait(true);
        }
    }

    private async Task OpenProjectAsync()
    {
        if (!await ResolveUnsavedAsync().ConfigureAwait(true))
        {
            return;
        }
        if (await PickProjectToOpen.Handle(Unit.Default).ConfigureAwait(true) is { } path)
        {
            await OpenAsync(path).ConfigureAwait(true);
        }
    }

    private async Task CloseProjectAsync()
    {
        if (!await ResolveUnsavedAsync().ConfigureAwait(true))
        {
            return;
        }
        _gui.LastProject = null;
        _gui.Save();
        Project = null;
    }

    private async Task ReopenLastAsync()
    {
        if (_gui.ReopenLastProject && _gui.LastProject is { } path && Directory.Exists(path))
        {
            await OpenAsync(path).ConfigureAwait(true);
        }
    }

    private async Task OpenAsync(string path)
    {
        Log.For(ProjectLog.Category).Opening(path);
        var (loaded, library, repair) = await Task.Run(() =>
        {
            var loaded = ProjectFolder.Load(path).Unwrap();
            return (loaded, _data.Library(), !loaded.ReadOnly && ProjectFolder.NeedsRepair(path));
        }).ConfigureAwait(true);
        if (repair)
        {
            var repaired = await AskRepair.Handle(Unit.Default).ConfigureAwait(true);
            Log.For(ProjectLog.Category).Repair(path, repaired);
            if (!repaired)
            {
                return;
            }
            await Task.Run(() => ProjectFolder.Repair(path)).ConfigureAwait(true);
        }
        await BindAsync(path, loaded, library).ConfigureAwait(true);
    }

    // opens the project bound to the modlist this folder was bound to here, while it is still in the library; else to the one asked for,
    // never one guessed
    private async Task BindAsync(string path, LoadedProject loaded, ModlistLibrary library)
    {
        var project = loaded.Project;
        var modlist = _gui.ModlistOf(path) is { } id && library.Entries.FirstOrDefault(e => e.Modlist.Id == id)?.Modlist is { } kept
            ? kept
            : await ChooseModlist.Handle(new ModlistPickerViewModel(library, _data.Modlists, project.Modlist)).ConfigureAwait(true);
        var bound = modlist is null ? project : project with { Modlist = Identity(modlist) ?? project.Modlist };
        Show(path, bound, loaded.ReadOnly, modlist, saved: project);
    }

    // opens the project in its folder as the recent one, remembering the modlist it is bound to there
    private ProjectViewModel Show(string path, Project project, bool readOnly, Modlist? modlist, Project saved)
    {
        var shown = Project = ProjectFor(path, project, readOnly, modlist, saved);
        _gui.Bind(path, modlist?.Id);
        _gui.Save();
        this.RaisePropertyChanged(nameof(RecentProjects));
        return shown;
    }

    private async Task RebindAsync()
    {
        var open = Project!;
        if (!await StopWorkAsync().ConfigureAwait(true))
        {
            return;
        }
        var library = await LoadLibraryAsync().ConfigureAwait(true);
        if (await ChooseModlist.Handle(new ModlistPickerViewModel(library, _data.Modlists, open.Project.Modlist)).ConfigureAwait(true) is not { } modlist)
        {
            return;
        }
        await SetTypedAsync(open).ConfigureAwait(true);
        await open.ChangedAsync().ConfigureAwait(true);
        if (Project != open)
        {
            return;
        }
        var current = open.Project;
        var rebound = Project = ProjectFor(open.Path, current with { Modlist = Identity(modlist) ?? current.Modlist }, open.NewerVersion, modlist, saved: open.Saved);
        _gui.Bind(open.Path, modlist.Id);
        _gui.Save();
        await rebound.SummarizeRebindAsync().ConfigureAwait(true);
    }

    private static ModlistIdentity? Identity(Modlist modlist) =>
        modlist.Source.ReadGame() is { } game ? ModlistIdentity.Of(modlist, game, ModlistNames.Of(modlist)) : null;

    private async Task ExportAsync()
    {
        var project = Project!;
        await SetTypedAsync(project).ConfigureAwait(true);
        var name = Core.Export.FileNames.Safe(project.Project.Name);
        var folder = Path.Combine(Path.GetDirectoryName(project.Path)!, name + " Export");
        // beside the built outfits, which are in the mod already
        var export = new ExportViewModel(project.Session!, project.Session!.BuiltFolder ?? folder, name);
        await ShowExport.Handle(export).ConfigureAwait(true);
    }

    private ProjectViewModel ProjectFor(string path, Project project, bool readOnly, Modlist? modlist, Project? saved = null)
    {
        var opened = new ProjectViewModel(path, project, readOnly, modlist, [.. _settings.EnabledPatchers(_loaded).Select(p => p.Patcher)], _settings.SessionOptions() with { UndoLimit = _gui.UndoLimit }, _data.Layouts, _filters, _presets, _runs, _data.LeftOff, () => _gui.PreviewSex, _machine, () => _gui.AutoSync, saved);
        opened.DynDolod = opened.DynDolod with { Programs = new(() => _settings.DynDolod, KeepDynDolod), Terrain = new(() => _settings.XLodGen, KeepXLodGen), Grass = new(() => _settings.FasterNgio, KeepFasterNgio) };
        opened.Lips = opened.Lips with { Chosen = () => _settings.LipGenerator, Keep = KeepLipGenerator };
        opened.Synth = opened.Synth with { Chosen = () => _settings.XVaSynth, Keep = KeepXVaSynth };
        opened.Programs = new(() => _settings.Programs, KeepPrograms);
        opened.Trusted = _sources;
        if (modlist is { } list)
        {
            opened.SynthesisConfigs = opened.SynthesisConfigs with { Chosen = () => _settings.SynthesisConfigs.GetValueOrDefault(list.Id), Keep = config => KeepSynthesisConfig(list.Id, config) };
        }
        return opened;
    }

    private void KeepPrograms(IReadOnlyList<CustomProgram> programs)
    {
        _settings.Programs = programs;
        _settings.Save();
    }

    private void KeepLipGenerator(string program)
    {
        _settings.LipGenerator = program;
        _settings.Save();
    }

    private void KeepXVaSynth(string program)
    {
        _settings.XVaSynth = program;
        _settings.Save();
    }

    private void KeepXLodGen(string program)
    {
        _settings.XLodGen = program;
        _settings.Save();
    }

    private void KeepFasterNgio(string program)
    {
        _settings.FasterNgio = program;
        _settings.Save();
    }

    private void KeepDynDolod(string program)
    {
        _settings.DynDolod = program;
        _settings.Save();
    }

    private void KeepSynthesisConfig(Guid modlist, string config)
    {
        _settings.SynthesisConfigs[modlist] = config;
        _settings.Save();
    }

    private async Task ImportAsync()
    {
        var project = Project!;
        await ShowImport.Handle(new ImportViewModel(project.Session!, project.GenerateAsync)).ConfigureAwait(true);
    }

    // the patcher's files are read only now, off the UI thread
    private async Task ImportRulesAsync(PatcherManifest patcher)
    {
        var project = Project!;
        var session = project.Session!;
        var files = await Task.Run(() => session.RuleFiles(patcher.Id)).ConfigureAwait(true);
        using var import = new RuleImportViewModel(session, patcher, files, project.GenerateAsync);
        await ShowRuleImport.Handle(import).ConfigureAwait(true);
    }

    // the installed rules' changes the user picks, as one undo step once the project opens
    private async Task TakeInRulesAsync(ProjectViewModel project)
    {
        await project.Opened.ConfigureAwait(true);
        if (project.Session is { } session)
        {
            await TakeInAsync(project, session, Strings.TakingInRules, ImportGenerator.Rules, () => session.RuleFiles(), taken => Formats.Format(Formats.NewProjectTookIn,
                taken.Rules, taken.Files, Punctuation.List(taken.Whole.Select(f => f.Mod ?? f.Path).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)), taken.Left)).ConfigureAwait(true);
        }
    }

    private async Task ImportRuleFolderAsync()
    {
        var project = Project!;
        var session = project.Session!;
        if (!_gui.RuleFolderHelpSeen)
        {
            if (!await ExplainRuleFolder.Handle(Unit.Default).ConfigureAwait(true))
            {
                return;
            }
            _gui.RuleFolderHelpSeen = true;
            _gui.Save();
        }
        if (await PickRuleFolder.Handle(Unit.Default).ConfigureAwait(true) is not { } folder)
        {
            return;
        }
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        await TakeInAsync(project, session, Formats.Format(Formats.ReadingRuleFolder, name), ImportGenerator.Folder, () => session.RuleFilesIn(folder),
            taken => Formats.Format(Formats.FolderTookIn, taken.Rules, taken.Files, name, taken.Left)).ConfigureAwait(true);
    }

    // the changes the user picks of the files' rules, as one undo step
    private async Task TakeInAsync(
        ProjectViewModel project, ProjectSession session, string reading, string generator, Func<IReadOnlyList<RuleFile>> read, Func<TakenIn, string> said)
    {
        IReadOnlyList<RuleFile> files = [], promoted = [];
        var goesOn = await project.WorkAsync(reading, async progress =>
            (files, promoted) = await Task.Run(() =>
            {
                var files = read();
                return (files, session.Promote([.. files.Where(f => f.Unimportable is null)], progress));
            }).ConfigureAwait(true)).ConfigureAwait(true);
        if (!goesOn || Project != project)
        {
            return;
        }
        var groups = ImportGroups.In(promoted, session.Patchers);
        var chosen = groups.Count == 0 ? new HashSet<ImportGroup>() : await ChooseRuleGroups.Handle(new RuleGroupsViewModel(groups)).ConfigureAwait(true);
        Log.For(ProjectLog.Category).TakingIn(chosen?.Count ?? 0, groups.Count);
        if (chosen is null || Project != project)
        {
            return;
        }
        bool Keep(Contract.Edits.Change change) => chosen.Contains(ImportGroups.Of(change, session.Patchers));
        await project.GenerateAsync(session.StepsOf(promoted, generator, Keep)).ConfigureAwait(true);
        var whole = promoted.Where(f => f.Rules.All(r => r.Changes.All(Keep))).ToList();
        Status = new(ImportText.WithUnmatched(said(new TakenIn(
            promoted.Sum(f => f.Rules.Count(r => r.Changes.Any(Keep))), promoted.Count(f => f.Rules.Any(r => r.Changes.Any(Keep))), whole, files.Count - whole.Count)),
            promoted.Sum(f => f.Unmatched)), StatusTone.Done);
    }

    private async Task ImportNpcChoicesAsync()
    {
        var project = Project!;
        if (await PickNpcChoicesFile.Handle(Unit.Default).ConfigureAwait(true) is not { } path || Project != project)
        {
            return;
        }
        await ShowNpcChoicesImport.Handle(new NpcChoicesImportViewModel(path, () => project.ReadNpcChoicesAsync(path), project.AddNpcAppearanceAsync)).ConfigureAwait(true);
    }

    private async Task ImportFromAsync(IImporter importer)
    {
        var project = Project!;
        var session = project.Session!;
        var (patcher, owner) = session.Patchers.Sessions.FirstOrDefault(s => s.Session.Importers.Contains(importer));
        var target = owner?.Writers is [var writer, ..] ? writer.Info.Id : Core.Export.EspWriter.Id;
        var generator = ImportGenerator.Of(patcher?.Id ?? importer.Info.Name);
        await ShowPatcherImport.Handle(new PatcherImportViewModel(importer, imported => session.ImportStep(importer.Info.Name, generator, target, imported), project.GenerateAsync))
            .ConfigureAwait(true);
    }

    // the save running or last run; saves go one at a time
    private Task _saving = Task.CompletedTask;

    private Task SaveAsync() => _saving = SavedAfter(_saving);

    private async Task SavedAfter(Task before)
    {
        await before.ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
        if (Project is not { } project)
        {
            return;
        }
        await SetTypedAsync(project).ConfigureAwait(true);
        var path = project.Path;
        var saving = project.Project;
        var session = project.Session;
        Task Save(bool overwrite) => project.WorkAsync(Strings.SavingProject, _ => Task.Run(() =>
        {
            ProjectFolder.Save(path, saving, overwrite);
            session?.KeepRecordTypes();
            session?.DropBuildData(saving);
        }));
        try
        {
            await Save(overwrite: false).ConfigureAwait(true);
        }
        catch (ProblemException e) when (e.Problem is ProjectFilesChanged)
        {
            if (!await AskOverwrite.AskAsync(new Confirmation(Strings.OverwriteTitle, Formats.Format(Formats.OverwriteMessage, project.DisplayName), Strings.OverwriteConfirm)).ConfigureAwait(true))
            {
                return;
            }
            await Save(overwrite: true).ConfigureAwait(true);
        }
        project.MarkSaved(saving);
        Log.For(ProjectLog.Category).Saved(path);
    }

    // what is refused stays in its field, and the status says why
    private async Task SetTypedAsync(ProjectViewModel project)
    {
        if (await project.SetTypedAsync().ConfigureAwait(true) is [var refused, ..])
        {
            Status = new(ProblemText.Of(refused), StatusTone.Error);
        }
    }

    private async Task ExportProjectZipAsync()
    {
        var project = Project!;
        await SetTypedAsync(project).ConfigureAwait(true);
        if (await PickProjectZipToSave.Handle(project.Project.Name + ProjectArchive.Extension).ConfigureAwait(true) is { } zip)
        {
            await Task.Run(() => ProjectArchive.Export(project.Project, zip)).ConfigureAwait(true);
            Log.For(ProjectLog.Category).Saved(zip);
        }
    }

    // the zip is read off the UI thread, then the layers picked come in as one undo step
    private async Task ImportLayersZipAsync()
    {
        var project = Project!;
        if (project.Session is not { } session || await PickProjectZipToOpen.Handle(Unit.Default).ConfigureAwait(true) is not { } zip)
        {
            return;
        }
        if (!(await Task.Run(() => ProjectArchive.Read(zip, session.LayerRoot)).ConfigureAwait(true)).TryGet(out var loaded, out var problem))
        {
            Status = new(ProblemText.Of(problem), StatusTone.Error);
            return;
        }
        // those of the layers taken in stay
        using var files = LayerHolds.Of(loaded.Project);
        var asked = new ImportLayersViewModel(
            loaded.Project, session.Modlist.Release, target => WriterText.Target(target, session.Writers));
        if (await AskImportLayers.Handle(asked).ConfigureAwait(true) && Project == project)
        {
            await project.EditAsync(asked.Apply).ConfigureAwait(true);
        }
    }

    private async Task ImportProjectZipAsync()
    {
        if (!await ResolveUnsavedAsync().ConfigureAwait(true) || await PickProjectZipToOpen.Handle(Unit.Default).ConfigureAwait(true) is not { } zip)
        {
            return;
        }
        var name = Path.GetFileName(zip);
        name = name.EndsWith(ProjectArchive.Extension, StringComparison.OrdinalIgnoreCase) ? name[..^ProjectArchive.Extension.Length] : Path.GetFileNameWithoutExtension(name);
        if (await PickNewProjectFolder.Handle(name).ConfigureAwait(true) is not { } folder)
        {
            return;
        }
        Log.For(ProjectLog.Category).Opening(zip);
        var (loaded, library) = await Task.Run(() => (ProjectArchive.Import(zip, folder).Unwrap(), _data.Library())).ConfigureAwait(true);
        await BindAsync(folder, loaded, library).ConfigureAwait(true);
    }

    // a project saved under a name of its own also names its modlist
    private static string Named(string project, string? modlist) =>
        modlist is null || modlist == project ? project : Punctuation.Qualified(project, modlist);

    // what taking rules in came to: the rules and files any change was taken from, the files taken whole, and the files left with changes not taken
    private sealed record TakenIn(int Rules, int Files, IReadOnlyList<RuleFile> Whole, int Left);
}
