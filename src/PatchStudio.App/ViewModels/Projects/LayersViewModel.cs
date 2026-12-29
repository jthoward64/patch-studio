// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Health;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A target a new layer can have.</summary>
/// <param name="Target">The writer ID.</param>
/// <param name="Name">What it is called.</param>
internal sealed record LayerTarget(string Target, string Name);

/// <summary>A row of the layers panel.</summary>
internal abstract class LayerTreeRow : ReactiveObject
{
    public abstract string Name { get; }

    public IReadOnlyList<LayerTreeRow> Children { get; init; } = [];

    /// <summary>Where the row keeps whether it is open, across rebuilds of the rows; null for a row that never opens.</summary>
    public LayerExpansion? Expansion { get; init; }

    public bool IsExpanded
    {
        get => Expansion?.IsOpen(ExpansionKey, OpenByDefault) ?? false;
        set
        {
            if (Expansion is { } expansion && value != IsExpanded)
            {
                expansion.Set(ExpansionKey, value);
                this.RaisePropertyChanged();
            }
        }
    }

    protected virtual string ExpansionKey => Name;

    protected virtual bool OpenByDefault => true;
}

/// <summary>Which rows of the layers panel are open, by key, so a row rebuilt after a change opens as it was left.</summary>
internal sealed class LayerExpansion
{
    private readonly Dictionary<string, bool> _open = [with(StringComparer.Ordinal)];

    public bool IsOpen(string key, bool fallback) => _open.GetValueOrDefault(key, fallback);

    public void Set(string key, bool open) => _open[key] = open;
}

/// <summary>A section of the stack: one target's layers, between the installed files its framework reads before and after them.</summary>
internal sealed class LayerSectionRow(string target, string name, LayerTarget? adds = null) : LayerTreeRow
{
    public string Target => target;

    /// <summary>The type a new layer in the section takes; null when no installed patcher writes it.</summary>
    public LayerTarget? Adds => adds;

    public override string Name => name;

    protected override string ExpansionKey => "section/" + target;
}

/// <summary>A layer of the project's.</summary>
/// <param name="id">The layer's ID.</param>
/// <param name="name">What the user calls it.</param>
/// <param name="target">Its target's writer ID.</param>
/// <param name="active">Whether edits go into it.</param>
/// <param name="enabled">Whether it counts.</param>
/// <param name="enable">Switches it on or off.</param>
internal sealed class LayerRow(string id, string name, string target, bool active, bool enabled, Action<string, bool> enable) : LayerTreeRow
{
    public string Id => id;

    public override string Name => name;

    public string Target => target;

    public bool IsActive => active;

    /// <summary>What made the layer, for a generated one; null for a layer made by hand.</summary>
    public LayerRun? Run { get; init; }

    /// <summary>For a generated layer, when it ran and how much it holds; null for a layer made by hand.</summary>
    public string? Detail { get; init; }

    /// <summary>For a generated layer, what made it, at which version.</summary>
    public string? Made => Run is { } run
        ? Formats.Format(
            global::PatchStudio.Synthesis.SynthesisLayers.Writes(run) ? Formats.LayersRunFromWrites : Formats.LayersRunFrom,
            PatchStudio.Tools.CustomTool.Of(run)?.Name ?? run.Generator, run.Version)
        : null;

    /// <summary>Why the generated layer is stale; null while it is not, or not yet worked out.</summary>
    public string? Stale
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsStale));
            this.RaisePropertyChanged(nameof(ShowsStaleBuild));
            this.RaisePropertyChanged(nameof(ShowsStaleTag));
        }
    }

    public bool IsStale => Stale is not null;

    /// <summary>What the checks found about the layer, leaving out what the user acknowledged; null for nothing.</summary>
    public LayerHealth? Health
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasHealth));
            this.RaisePropertyChanged(nameof(HealthGlyph));
            this.RaisePropertyChanged(nameof(HealthTip));
            this.RaisePropertyChanged(nameof(HealthWarns));
            this.RaisePropertyChanged(nameof(HealthFails));
        }
    }

    public bool HasHealth => Health is not null;

    public string? HealthGlyph => Health is { } found ? PatchStudio.ViewModels.Health.HealthGlyph.Of(found.Level) : null;

    public string? HealthTip => Health is { } found ? Formats.Format(Formats.LayersHealthTip, found.Count) : null;

    public bool HealthWarns => Health?.Level == HealthLevel.Warning;

    public bool HealthFails => Health?.Level == HealthLevel.Problem;

    /// <summary>Whether its stale tag builds it when clicked.</summary>
    public bool ShowsStaleBuild => IsStale && CanBuild;

    /// <summary>Whether its stale tag only says so, as for one of the user's programs.</summary>
    public bool ShowsStaleTag => IsStale && !CanBuild;

    /// <summary>Whether BodySlide builds the layer's files.</summary>
    public bool IsBodySlide { get; init; }

    /// <summary>Whether PGPatcher makes the layer.</summary>
    public bool IsPgPatcher { get; init; }

    /// <summary>Whether Pandora makes the layer.</summary>
    public bool IsPandora { get; init; }

    /// <summary>Whether LipGenerator makes the layer's lip data.</summary>
    public bool IsLips { get; init; }

    /// <summary>Whether xVASynth makes the layer's voice files.</summary>
    public bool IsSynth { get; init; }

    /// <summary>Whether it is a Restored Fields layer.</summary>
    public bool IsRestoredFields { get; init; }

    /// <summary>Whether it builds the faces chosen for NPCs.</summary>
    public bool IsNpcAppearance { get; init; }

    /// <summary>Whether DynDOLOD makes the layer.</summary>
    public bool IsDynDolod { get; init; }

    /// <summary>Whether xLODGen makes the layer.</summary>
    public bool IsTerrain { get; init; }

    /// <summary>Whether FasterNGIO makes the layer.</summary>
    public bool IsGrass { get; init; }

    /// <summary>Whether EasyLODF4 makes the layer.</summary>
    public bool IsEasyLodF4 { get; init; }

    /// <summary>Whether lodlite makes the layer.</summary>
    public bool IsLodlite { get; init; }

    /// <summary>Whether one of the user's programs makes the layer.</summary>
    public bool IsProgram => Run?.Generator == PatchStudio.Tools.CustomTool.Made;

    public bool IsPrevis => Run?.Generator == global::PatchStudio.Previsibine.PrevisTool.Made;

    /// <summary>Whether it is made for far away.</summary>
    public bool IsLod => IsDynDolod || IsTerrain || IsEasyLodF4 || IsLodlite;

    /// <summary>Whether a program builds its files into the project's mod.</summary>
    public bool IsBuilt => IsBodySlide || IsPgPatcher || IsPandora || IsLips || IsSynth || IsNpcAppearance || IsLod || IsGrass;

    /// <summary>Whether files were built for it that are still in the project's mod, put aside or not.</summary>
    public bool HasBuiltFiles
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the layer can take another type.</summary>
    public bool Retypes => !IsBuilt;

    /// <summary>How the files of a layer built by a program stand; null for any other layer, or while not yet worked out.</summary>
    public Tools.LayerBuild? Build
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(BuildTag));
            this.RaisePropertyChanged(nameof(BuildReasons));
            this.RaisePropertyChanged(nameof(HasBuildTag));
            this.RaisePropertyChanged(nameof(Below));
        }
    }

    /// <summary>What is not as it should be with them.</summary>
    public string? BuildTag => Build?.Tag;

    public string? BuildReasons => Build?.Reasons;

    public bool HasBuildTag => BuildTag is not null;

    /// <summary>The line under the name.</summary>
    public string? Below => Build?.Detail ?? Detail;

    /// <summary>How much of the layer does nothing: Edits later layers decide again and mask entries that leave nothing out; null when none, or not
    /// yet worked out.</summary>
    public string? Unused
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasUnused));
        }
    }

    public bool HasUnused => Unused is not null;

    /// <summary>On how many records the layer's framework reads it back from the written file otherwise than its Edits mean; null when none, or not
    /// yet worked out.</summary>
    public string? Misread
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsMisread));
        }
    }

    public bool IsMisread => Misread is not null;

    /// <summary>What made the layer, for a generated one.</summary>
    public IGenerator? Generator { get; init; }

    /// <summary>Whether something builds it.</summary>
    public bool Builds { get; init; }

    /// <summary>Whether Build builds it; one of the user's programs is run from its own menu.</summary>
    public bool CanBuild => Builds && !IsProgram;

    public bool IsEnabled
    {
        get => enabled;
        set
        {
            if (value != enabled)
            {
                enable(id, value);
            }
        }
    }
}

/// <summary>A folder of layers.</summary>
internal sealed class FolderRow(string id, string name) : LayerTreeRow
{
    public string Id => id;

    public override string Name => name;

    protected override string ExpansionKey => "folder/" + id;
}

/// <summary>Installed files a framework reads, read only, collapsed until opened.</summary>
/// <param name="name">What the files are.</param>
/// <param name="key">Which of its section's installed rows it is, the same across rebuilds.</param>
internal sealed class InstalledRow(string name, string key) : LayerTreeRow
{
    public override string Name => name;

    protected override string ExpansionKey => "installed/" + key;

    protected override bool OpenByDefault => false;
}

/// <summary>An installed file, or a plugin of the load order.</summary>
internal sealed class InstalledFileRow(string name) : LayerTreeRow
{
    public override string Name => name;
}

/// <summary>The project's layers by section in the order the game applies them, each changed as one undo step.</summary>
internal sealed class LayersViewModel : ReactiveObject, IDisposable
{
    private readonly Func<ProjectSession?> _session;
    private readonly Func<Project> _project;
    private readonly Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> _change;
    private readonly IDisposable _refresh;
    private readonly LayerExpansion _expansion = new();
    private readonly Subject<Unit> _staleRequests = new();
    private readonly IDisposable _stale;
    // the session the installed files were read for, and what is installed around each section by target with its rows
    private ProjectSession? _installedFor;
    private Dictionary<string, InstalledAround> _installed = [];
    // counts refreshes, so only the latest one's installed files are shown
    private int _refreshes;
    // whether staleness was asked for while out of view
    private bool _staleWanted;
    // each generated layer's staleness, and each layer's unused part, as last worked out, shown on its rows until worked out again
    private readonly Dictionary<string, string?> _staleness = [with(StringComparer.Ordinal)];
    private IReadOnlyDictionary<string, LayerHealth> _health = new Dictionary<string, LayerHealth>();
    private readonly Dictionary<string, Tools.LayerBuild> _builds = [with(StringComparer.Ordinal)];

    // the layers with built files, kept as the rows are made again
    private readonly HashSet<string> _built = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string?> _unused = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string?> _misread = [with(StringComparer.Ordinal)];
    // the latest pass of each kind; a pass started since cancels it, so an older pass never lands over a newer one
    private CancellationTokenSource _stalePass = new();
    private CancellationTokenSource _unusedPass = new();
    private CancellationTokenSource _buildPass = new();
    private readonly BodySlide.BodySlideRunner? _bodySlide;
    private readonly PgPatcher.PgPatcherRunner? _pgPatcher;
    private readonly Pandora.PandoraRunner? _pandora;
    private readonly LipSync.LipRunner? _lips;
    private readonly VoiceSynth.SynthRunner? _synth;
    private readonly Previsibine.PrevisRunner? _previs;
    private readonly Tools.DerivedLayerRunner? _derived;
    private readonly DynDolod.LodRunners? _lod;
    private readonly Tools.LayerBuilders? _builders;

    /// <param name="session">The open project; null until it opens, or when no modlist is bound.</param>
    /// <param name="project">The project as it stands, its layers shown read only while there is no session.</param>
    /// <param name="change">Runs a change to the project as the project view does, offering another layer when one is refused.</param>
    /// <param name="activate">Makes a layer active.</param>
    /// <param name="changed">Ticks after each change to the project.</param>
    /// <param name="builders">Builds layers, asking first about those below that need it.</param>
    /// <param name="select">Selects records in the record list.</param>
    /// <param name="addSynthesis">Runs a Synthesis patcher into a new layer.</param>
    /// <param name="filter">Narrows the record list to a layer's records, by its ID and name.</param>
    /// <param name="showEdits">Shows a layer's Edits, by its ID and name.</param>
    /// <param name="bodySlide">Adds and builds BodySlide layers.</param>
    /// <param name="pgPatcher">Adds and runs PGPatcher layers.</param>
    /// <param name="pandora">Adds and runs Pandora layers.</param>
    /// <param name="lod">Adds and runs DynDOLOD, xLODGen and grass cache layers.</param>
    /// <param name="programs">Adds and runs layers of the user's programs.</param>
    /// <param name="showHealth">Opens Health Checks at what it found about a layer, by its ID.</param>
    /// <param name="npcAppearance">Adds and builds NPC Appearance layers.</param>
    /// <param name="derived">Adds and builds derived layers.</param>
    /// <param name="lips">Adds and builds LipGenerator layers.</param>
    /// <param name="synth">Adds and builds xVASynth layers.</param>
    /// <param name="previs">Adds and builds previs layers.</param>
    /// <param name="canRerun">Whether a layer can be run again now, such as while no other work runs; always when null.</param>
    public LayersViewModel(
        Func<ProjectSession?> session, Func<Project> project, Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change, Func<string, Task> activate, IObservable<Unit> changed,
        Tools.LayerBuilders? builders = null, Action<IReadOnlySet<Mutagen.Bethesda.Plugins.FormKey>>? select = null, Func<Task>? addSynthesis = null,
        Action<string, string>? filter = null, Func<string, string, Task>? showEdits = null, IObservable<bool>? canRerun = null, BodySlide.BodySlideRunner? bodySlide = null,
        PgPatcher.PgPatcherRunner? pgPatcher = null, Pandora.PandoraRunner? pandora = null, DynDolod.LodRunners? lod = null, CustomPrograms.ProgramRunner? programs = null,
        Func<string, Task>? showHealth = null, NpcAppearance.NpcAppearanceRunner? npcAppearance = null, Tools.DerivedLayerRunner? derived = null, LipSync.LipRunner? lips = null, VoiceSynth.SynthRunner? synth = null,
        Previsibine.PrevisRunner? previs = null)
    {
        ShowHealthOf = ReactiveCommand.CreateFromTask<LayerRow>(r => showHealth?.Invoke(r.Id) ?? Task.CompletedTask);
        (_bodySlide, _pgPatcher, _pandora, _lod, _builders, _derived, _lips, _synth, _previs) = (bodySlide, pgPatcher, pandora, lod, builders, derived, lips, synth, previs);
        AddBodySlide = ReactiveCommand.CreateFromTask(() => bodySlide?.AddAsync() ?? Task.CompletedTask, canRerun);
        ChooseOutfits = ReactiveCommand.CreateFromTask<IReadOnlyCollection<Core.Projects.OutfitId>>(o => bodySlide?.ChooseAsync(o) ?? Task.CompletedTask, canRerun);
        AddCustomOutfits = ReactiveCommand.CreateFromTask(() => bodySlide?.AddAsync(custom: true) ?? Task.CompletedTask, canRerun);
        Build = ReactiveCommand.CreateFromTask<LayerRow>(r => builders?.BuildAsync(r.Id) ?? Task.CompletedTask, canRerun);
        BuildOutfits = ReactiveCommand.CreateFromTask(() => Guarded(LowestOutfits(), () => bodySlide?.BuildAsync()), canRerun);
        AddPgPatcher = ReactiveCommand.CreateFromTask(() => Added(pgPatcher is null ? null : pgPatcher.AddAsync), canRerun);
        SetPatching = ReactiveCommand.CreateFromTask<LayerRow>(r => pgPatcher?.ChooseAsync(r.Id) ?? Task.CompletedTask, canRerun);
        PatchFresh = ReactiveCommand.CreateFromTask<LayerRow>(r => Guarded(r.Id, () => pgPatcher?.BuildAsync(r.Id, fresh: true)), canRerun);
        AddPandora = ReactiveCommand.CreateFromTask(() => Added(pandora is null ? null : pandora.AddAsync), canRerun);
        SetBehaviors = ReactiveCommand.CreateFromTask<LayerRow>(r => pandora?.ChooseAsync(r.Id) ?? Task.CompletedTask, canRerun);
        AddLips = ReactiveCommand.CreateFromTask(() => Added(lips is null ? null : lips.AddAsync), canRerun);
        SetLips = ReactiveCommand.CreateFromTask<LayerRow>(r => lips?.ChooseAsync(r.Id) ?? Task.CompletedTask, canRerun);
        AddSynth = ReactiveCommand.CreateFromTask(() => Added(synth is null ? null : synth.AddAsync), canRerun);
        SetSynth = ReactiveCommand.CreateFromTask<LayerRow>(r => synth?.ChooseAsync(r.Id) ?? Task.CompletedTask, canRerun);
        PickFields = ReactiveCommand.CreateFromTask<LayerRow>(r => derived?.ChooseAsync(r.Id) ?? Task.CompletedTask, canRerun);
        AddNpcAppearance = ReactiveCommand.CreateFromTask(() => npcAppearance?.AddAsync() ?? Task.CompletedTask, canRerun);
        AddMergedLists = ReactiveCommand.CreateFromTask(() => Added(derived is null ? null : () => derived.AddAsync(DerivedLayer.MergedLists)), canRerun);
        AddRestoredFields = ReactiveCommand.CreateFromTask(() => Added(derived is null ? null : () => derived.AddAsync(DerivedLayer.RestoredFields)), canRerun);
        AddDynDolod = ReactiveCommand.CreateFromTask(() => Added(lod is null ? null : lod.Detail.AddAsync), canRerun);
        AddTerrain = ReactiveCommand.CreateFromTask(() => Added(lod is null ? null : lod.Terrain.AddAsync), canRerun);
        AddGrass = ReactiveCommand.CreateFromTask(() => Added(lod is null ? null : lod.Grass.AddAsync), canRerun);
        AddEasyLodF4 = ReactiveCommand.CreateFromTask(() => Added(lod is null ? null : lod.Distance.AddAsync), canRerun);
        AddLodlite = ReactiveCommand.CreateFromTask(() => Added(lod is null ? null : lod.Lodlite.AddAsync), canRerun);
        SetLod = ReactiveCommand.CreateFromTask<LayerRow>(r => LodOf(r)?.ChooseAsync(r.Id) ?? Task.CompletedTask, canRerun);
        SetUpLod = ReactiveCommand.CreateFromTask<LayerRow>(r => Guarded(r.Id, () => LodOf(r)?.SetUpAsync(r.Id)), canRerun);
        BuildFreshLod = ReactiveCommand.CreateFromTask<LayerRow>(r => Guarded(r.Id, () => LodOf(r)?.BuildAsync(r.Id, fresh: true, CancellationToken.None)), canRerun);
        AddProgram = ReactiveCommand.CreateFromTask(() => programs?.AddAsync() ?? Task.CompletedTask, canRerun);
        AddPrevis = ReactiveCommand.CreateFromTask(() => previs?.AddAsync() ?? Task.CompletedTask, canRerun);
        SetCells = ReactiveCommand.CreateFromTask<LayerRow>(r => Guarded(r.Id, () => previs?.ChooseAsync(r.Id)), canRerun);
        RunFromScratch = ReactiveCommand.CreateFromTask<LayerRow>(r => Guarded(r.Id, () => programs?.RerunAsync(r.Id, last: false)), canRerun);
        RunFromLast = ReactiveCommand.CreateFromTask<LayerRow>(r => Guarded(r.Id, () => programs?.RerunAsync(r.Id, last: true)), canRerun);
        AddSynthesis = ReactiveCommand.CreateFromTask(() => addSynthesis?.Invoke() ?? Task.CompletedTask);
        SelectRecords = ReactiveCommand.Create<LayerRow>(r =>
        {
            if (session() is { } open)
            {
                select?.Invoke(open.ContentOf(r.Id).Records);
            }
        });
        FilterRecords = ReactiveCommand.Create<LayerRow>(r => filter?.Invoke(r.Id, r.Name));
        ShowEdits = ReactiveCommand.CreateFromTask<LayerRow>(r => showEdits?.Invoke(r.Id, r.Name) ?? Task.CompletedTask);
        (_session, _project, _change) = (session, project, change);
        _refresh = changed.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Refresh());
        // a run of changes asks once, after the last
        _stale = _staleRequests.Throttle(TimeSpan.FromMilliseconds(250)).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Stale());
        Add = ReactiveCommand.CreateFromTask<LayerTarget>(t => Change((s, p) => s.AddLayer(id => new RulesLayer(id, t.Name, t.Target), p)));
        Activate = ReactiveCommand.CreateFromTask<LayerRow>(r => r.IsActive ? Task.CompletedTask : activate(r.Id));
        Delete = ReactiveCommand.CreateFromTask<LayerRow>(async r =>
        {
            if (await AgreedAsync(r, Strings.LayersDeleteTitle, Formats.LayersDeleteIntro, Strings.LayersDeleteConfirm, asksOfNone: false).ConfigureAwait(true))
            {
                await Edit(p => LayerOperations.Delete(p, r.Id)).ConfigureAwait(true);
            }
        });
        ClearBuilt = ReactiveCommand.CreateFromTask<LayerRow>(ClearBuiltAsync, canRerun);
        MoveUp = ReactiveCommand.CreateFromTask<LayerRow>(r => Edit(p => LayerOperations.MoveWithin(p, r.Id, 1)));
        MoveDown = ReactiveCommand.CreateFromTask<LayerRow>(r => Edit(p => LayerOperations.MoveWithin(p, r.Id, -1)));
        Rename = ReactiveCommand.CreateFromTask<LayerRow>(async r =>
        {
            if (await Named(Strings.LayersRenameTitle, r.Name).ConfigureAwait(true) is { } name)
            {
                await Edit(p => LayerOperations.Rename(p, r.Id, name)).ConfigureAwait(true);
            }
        });
        NewFolder = ReactiveCommand.CreateFromTask<LayerRow>(async r =>
        {
            if (await Named(Strings.LayersFolderTitle, Strings.LayersFolderName).ConfigureAwait(true) is { } name)
            {
                await Edit(p => LayerOperations.NewFolder(p, r.Id, name)).ConfigureAwait(true);
            }
        });
        RenameFolder = ReactiveCommand.CreateFromTask<FolderRow>(async f =>
        {
            if (await Named(Strings.LayersFolderTitle, f.Name).ConfigureAwait(true) is { } name)
            {
                await Edit(p => LayerOperations.RenameFolder(p, f.Id, name)).ConfigureAwait(true);
            }
        });
        RemoveFolder = ReactiveCommand.CreateFromTask<FolderRow>(f => Edit(p => LayerOperations.RemoveFolder(p, f.Id)));
        Retype = ReactiveCommand.CreateFromTask<(LayerRow Layer, LayerTarget Target)>(RetypeAsync);
        Drop = ReactiveCommand.CreateFromTask<(string Layer, string Onto, LayerDrop Where)>(d => Edit(p => d.Where switch
        {
            LayerDrop.Above => LayerOperations.MoveAbove(p, d.Layer, d.Onto),
            LayerDrop.Below => LayerOperations.MoveBelow(p, d.Layer, d.Onto),
            _ => LayerOperations.MoveInto(p, d.Layer, d.Onto),
        }));
        Observable.Merge(
                Add.ThrownExceptions, AddSynthesis.ThrownExceptions, AddBodySlide.ThrownExceptions, BuildOutfits.ThrownExceptions, AddCustomOutfits.ThrownExceptions, Build.ThrownExceptions, AddPgPatcher.ThrownExceptions, SetPatching.ThrownExceptions, PatchFresh.ThrownExceptions, AddPandora.ThrownExceptions, SetBehaviors.ThrownExceptions, AddLips.ThrownExceptions, SetLips.ThrownExceptions, AddSynth.ThrownExceptions, SetSynth.ThrownExceptions, PickFields.ThrownExceptions, AddNpcAppearance.ThrownExceptions, AddMergedLists.ThrownExceptions, AddRestoredFields.ThrownExceptions, AddDynDolod.ThrownExceptions, AddTerrain.ThrownExceptions, AddGrass.ThrownExceptions, AddEasyLodF4.ThrownExceptions, AddLodlite.ThrownExceptions, SetLod.ThrownExceptions, SetUpLod.ThrownExceptions, BuildFreshLod.ThrownExceptions, AddProgram.ThrownExceptions, AddPrevis.ThrownExceptions, SetCells.ThrownExceptions, RunFromScratch.ThrownExceptions, RunFromLast.ThrownExceptions, ShowEdits.ThrownExceptions, Activate.ThrownExceptions, Delete.ThrownExceptions, ClearBuilt.ThrownExceptions, MoveUp.ThrownExceptions,
                MoveDown.ThrownExceptions, Rename.ThrownExceptions, NewFolder.ThrownExceptions, RenameFolder.ThrownExceptions, RemoveFolder.ThrownExceptions, Retype.ThrownExceptions, Drop.ThrownExceptions)
            .Subscribe(e => Error = ProblemText.Of(e));
        Refresh();
    }

    /// <summary>The sections in the order the game applies them.</summary>
    public IReadOnlyList<LayerSectionRow> Sections
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The targets a new layer can have: the plugin, then each installed framework's.</summary>
    public IReadOnlyList<LayerTarget> Targets
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Why the last change could not be made; null when it was.</summary>
    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<LayerTarget, Unit> Add { get; }

    public ReactiveCommand<LayerRow, Unit> Activate { get; }

    public ReactiveCommand<LayerRow, Unit> Delete { get; }

    /// <summary>Deletes the files built for a layer, after asking.</summary>
    public ReactiveCommand<LayerRow, Unit> ClearBuilt { get; }

    /// <summary>Runs a Synthesis patcher into a new layer.</summary>
    public ReactiveCommand<Unit, Unit> AddSynthesis { get; }

    /// <summary>Adds a layer of outfit groups for BodySlide to build in one shape.</summary>
    public ReactiveCommand<Unit, Unit> AddBodySlide { get; }

    /// <summary>Has the project's BodySlide layer, or a new one, build the outfits, each chosen by itself.</summary>
    public ReactiveCommand<IReadOnlyCollection<Core.Projects.OutfitId>, Unit> ChooseOutfits { get; }

    /// <summary>Adds a layer of outfits for BodySlide to build, each with settings of its own.</summary>
    public ReactiveCommand<Unit, Unit> AddCustomOutfits { get; }

    /// <summary>Builds a layer by running what makes it, asking first about the layers below it that need building.</summary>
    public ReactiveCommand<LayerRow, Unit> Build { get; }

    /// <summary>Opens Health Checks at what it found about the layer.</summary>
    public ReactiveCommand<LayerRow, Unit> ShowHealthOf { get; }

    /// <summary>Shows on each layer what the checks found about it.</summary>
    /// <param name="layers">What they found, by layer ID.</param>
    public void ShowHealth(IReadOnlyDictionary<string, LayerHealth> layers)
    {
        _health = layers;
        foreach (var row in Sections.SelectMany(Rows))
        {
            row.Health = layers.GetValueOrDefault(row.Id);
        }
    }

    /// <summary>Builds what the BodySlide layers are missing.</summary>
    public ReactiveCommand<Unit, Unit> BuildOutfits { get; }

    /// <summary>Sets how PGPatcher patches meshes in a new layer.</summary>
    public ReactiveCommand<Unit, Unit> AddPgPatcher { get; }

    /// <summary>Changes how a PGPatcher layer patches meshes.</summary>
    public ReactiveCommand<LayerRow, Unit> SetPatching { get; }


    /// <summary>Runs PGPatcher for its layer from nothing.</summary>
    public ReactiveCommand<LayerRow, Unit> PatchFresh { get; }

    /// <summary>Sets the behavior patches a new layer applies.</summary>
    public ReactiveCommand<Unit, Unit> AddPandora { get; }

    /// <summary>Changes the behavior patches a Pandora layer applies.</summary>
    public ReactiveCommand<LayerRow, Unit> SetBehaviors { get; }

    /// <summary>Sets the mods a new layer makes lip data for.</summary>
    public ReactiveCommand<Unit, Unit> AddLips { get; }

    /// <summary>Changes the mods a LipGenerator layer makes lip data for.</summary>
    public ReactiveCommand<LayerRow, Unit> SetLips { get; }

    /// <summary>Sets the lines a new layer makes voice files for.</summary>
    public ReactiveCommand<Unit, Unit> AddSynth { get; }

    /// <summary>Changes the lines and voices of an xVASynth layer.</summary>
    public ReactiveCommand<LayerRow, Unit> SetSynth { get; }

    /// <summary>Changes which fields a Restored Fields layer gives back.</summary>
    public ReactiveCommand<LayerRow, Unit> PickFields { get; }

    /// <summary>Adds a layer that builds the faces chosen for NPCs.</summary>
    public ReactiveCommand<Unit, Unit> AddNpcAppearance { get; }

    /// <summary>Adds a Merged Lists layer and builds it.</summary>
    public ReactiveCommand<Unit, Unit> AddMergedLists { get; }

    /// <summary>Adds a Restored Fields layer and builds it.</summary>
    public ReactiveCommand<Unit, Unit> AddRestoredFields { get; }

    /// <summary>Sets how a new layer makes distant detail.</summary>
    public ReactiveCommand<Unit, Unit> AddDynDolod { get; }

    /// <summary>Sets how a new layer makes distant terrain.</summary>
    public ReactiveCommand<Unit, Unit> AddTerrain { get; }

    /// <summary>Sets how a new layer makes a grass cache.</summary>
    public ReactiveCommand<Unit, Unit> AddGrass { get; }

    /// <summary>Sets how a new layer makes distant terrain, objects and grass with EasyLODF4.</summary>
    public ReactiveCommand<Unit, Unit> AddEasyLodF4 { get; }

    /// <summary>Sets how a new layer makes distant terrain, objects and trees with lodlite.</summary>
    public ReactiveCommand<Unit, Unit> AddLodlite { get; }

    /// <summary>Changes how a DynDOLOD, xLODGen, grass cache, EasyLODF4 or lodlite layer is made.</summary>
    public ReactiveCommand<LayerRow, Unit> SetLod { get; }


    /// <summary>Opens DynDOLOD or xLODGen for the user to set its layer up.</summary>
    public ReactiveCommand<LayerRow, Unit> SetUpLod { get; }

    /// <summary>Runs TexGen and DynDOLOD for a layer, TexGen also when what it made before would do.</summary>
    public ReactiveCommand<LayerRow, Unit> BuildFreshLod { get; }

    /// <summary>Runs one of the user's programs into a new layer.</summary>
    public ReactiveCommand<Unit, Unit> AddProgram { get; }

    /// <summary>Asks which cells to build, then builds their precombines and previs into a new layer.</summary>
    public ReactiveCommand<Unit, Unit> AddPrevis { get; }

    /// <summary>Asks again which cells a previs layer builds.</summary>
    public ReactiveCommand<LayerRow, Unit> SetCells { get; }

    /// <summary>Runs the program that made the layer again, showing it only the layers below.</summary>
    public ReactiveCommand<LayerRow, Unit> RunFromScratch { get; }

    /// <summary>Runs the program that made the layer again, showing it what the layer holds too.</summary>
    public ReactiveCommand<LayerRow, Unit> RunFromLast { get; }

    /// <summary>Whether DynDOLOD, xLODGen, lodlite and grass cache layers can be made for the project's game.</summary>
    public bool OffersLod
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether EasyLODF4 layers can be made for the project's game.</summary>
    public bool OffersEasyLodF4
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether lip data can be made for the project's game.</summary>
    public bool OffersLips
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether voice files can be made for the project's game.</summary>
    public bool OffersSynth
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether Pandora takes the project's game.</summary>
    public bool OffersPandora
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether previsibine builds the project's game.</summary>
    public bool OffersPrevis
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether PGPatcher patches the project's game.</summary>
    public bool OffersPgPatcher
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Selects the records the layer's Edits reach in the record list.</summary>
    public ReactiveCommand<LayerRow, Unit> SelectRecords { get; }

    /// <summary>Narrows the record list to the records the layer's Edits reach.</summary>
    public ReactiveCommand<LayerRow, Unit> FilterRecords { get; }


    /// <summary>Shows the Edits the layer makes, on records of every type.</summary>
    public ReactiveCommand<LayerRow, Unit> ShowEdits { get; }

    public ReactiveCommand<LayerRow, Unit> MoveUp { get; }

    public ReactiveCommand<LayerRow, Unit> MoveDown { get; }

    public ReactiveCommand<LayerRow, Unit> Rename { get; }

    public ReactiveCommand<LayerRow, Unit> NewFolder { get; }

    public ReactiveCommand<FolderRow, Unit> RenameFolder { get; }

    public ReactiveCommand<FolderRow, Unit> RemoveFolder { get; }

    public ReactiveCommand<(LayerRow Layer, LayerTarget Target), Unit> Retype { get; }

    /// <summary>Moves a layer dropped on a row of its section: above or below a layer, or into a folder.</summary>
    public ReactiveCommand<(string Layer, string Onto, LayerDrop Where), Unit> Drop { get; }

    /// <summary>Asks for a name, starting from the one given: true to use it.</summary>
    public Interaction<EditValueViewModel, bool> AskName { get; } = new();

    /// <summary>Asks whether to retype a layer whose content the new type cannot all hold, saying what moves: true to go on.</summary>
    public Interaction<Confirmation, bool> AskRetype { get; } = new();

    /// <summary>Asks whether to delete files built for a layer, saying how large they are: true to go on.</summary>
    public Interaction<Confirmation, bool> AskDeleteBuilt { get; } = new();

    /// <summary>Whether the layer can be dropped on the row: the row is a layer or folder of the same section.</summary>
    public bool CanDrop(string layer, string onto) => Sections.FirstOrDefault(s => Contains(s, layer)) is { } section && Contains(section, onto) && layer != onto;

    public void Dispose()
    {
        _refreshes++;
        _refresh.Dispose();
        _stale.Dispose();
        _staleRequests.Dispose();
        _stalePass.Cancel();
        _stalePass.Dispose();
        _unusedPass.Cancel();
        _unusedPass.Dispose();
        _buildPass.Cancel();
        _buildPass.Dispose();
    }

    private void Stale()
    {
        _staleWanted = !IsShown;
        StaleFound = Task.CompletedTask;
        if (IsShown && _session() is { } session)
        {
            var (stale, unused, builds) = (Restart(ref _stalePass), Restart(ref _unusedPass), Restart(ref _buildPass));
            StaleFound = StaleAsync(session, [.. Sections.SelectMany(Rows).Where(r => r.Run is not null)], stale);
            StaleFound.Watched(stale);
            UnusedAsync(session, [.. Sections.SelectMany(Rows)], unused).Watched(unused);
            BuildsAsync(session, [.. Sections.SelectMany(Rows).Where(r => r.IsBuilt)], builds).Watched(builds);
        }
    }

    private async Task RetypeAsync((LayerRow Layer, LayerTarget Target) retype)
    {
        if (_session() is not { } session || retype.Layer.Target == retype.Target.Target)
        {
            return;
        }
        var (rules, records, into) = session.RetypeMoves([retype.Layer.Id], retype.Target.Target);
        if ((rules > 0 || records > 0)
            && !await AskRetype.AskAsync(new Confirmation(
                Strings.LayersRetypeTitle, Formats.Format(Formats.LayersRetypeIntro, retype.Target.Name, rules, records, NameOf(session, into!)), Strings.LayersRetypeConfirm)).ConfigureAwait(true))
        {
            return;
        }
        await _change((s, _) => s.Retype([retype.Layer.Id], retype.Target.Target)).ConfigureAwait(true);
    }

    // reads the size again, as a build may have ended since the row was made
    private async Task<bool> AgreedAsync(LayerRow row, string title, System.Text.CompositeFormat intro, string confirm, bool asksOfNone)
    {
        var (files, size) = row.IsBuilt && _session() is { } session ? await Task.Run(() => session.BuiltSizes().GetValueOrDefault(row.Id)).ConfigureAwait(true) : default;
        return files == 0 ? !asksOfNone : await AskDeleteBuilt.AskAsync(new Confirmation(title, Formats.Format(intro, row.Name, SizeText.Of(size)), confirm)).ConfigureAwait(true);
    }

    private async Task ClearBuiltAsync(LayerRow row)
    {
        if (!await AgreedAsync(row, Strings.LayersClearBuilt, Formats.LayersClearBuiltIntro, Strings.LayersClearBuiltConfirm, asksOfNone: true).ConfigureAwait(true))
        {
            return;
        }
        IReadOnlyList<Contract.Problem> left = [];
        Error = null;
        await _change((s, _) =>
        {
            left = s.ClearBuilt(row.Id);
            return s.Replay;
        }).ConfigureAwait(true);
        if (left.Count > 0)
        {
            Error = string.Join('\n', left.Take(Listed).Select(p => ProblemText.Of(p)));
        }
    }

    // a file for each voice line is not a message
    private const int Listed = 6;

    // every layer row under a row, folders opened
    private static IEnumerable<LayerRow> Rows(LayerTreeRow row) => row is LayerRow layer ? [layer] : row.Children.SelectMany(Rows);

    // staleness reads files and replays nothing, but reads every input a run kept, so it is worked out off the UI thread
    // cancels the pass before; the caller is on the UI thread, as each pass is when it lands
    private static CancellationToken Restart(ref CancellationTokenSource pass)
    {
        pass.Cancel();
        pass.Dispose();
        pass = new CancellationTokenSource();
        return pass.Token;
    }

    private async Task StaleAsync(ProjectSession session, IReadOnlyList<LayerRow> rows, CancellationToken cancel)
    {
        if (rows.Count == 0)
        {
            return;
        }
        var found = await Task.Run(() => rows.Select(r =>
        {
            cancel.ThrowIfCancellationRequested();
            return (Row: r, Staleness: session.StalenessOf(r.Id));
        }).ToList(), cancel).ConfigureAwait(true);
        if (cancel.IsCancellationRequested)
        {
            return;
        }
        foreach (var (row, staleness) in found)
        {
            row.Stale = staleness.Stale ? Punctuation.List(staleness.Reasons.Select(Reason)) : null;
            _staleness[row.Id] = row.Stale;
        }
    }

    private Task Guarded(string? layer, Func<Task?> run) => _builders is null ? run() ?? Task.CompletedTask : _builders.GuardAsync(layer, () => run() ?? Task.CompletedTask);

    private async Task Added(Func<Task<string?>>? add)
    {
        if (add is not null && await add().ConfigureAwait(true) is { } layer && _builders is not null)
        {
            await _builders.BuildAsync(layer).ConfigureAwait(true);
        }
    }

    private string? LowestOutfits() => _session() is { } open ? open.Project.Enabled(open.LayerOrder).FirstOrDefault(l => l.Settings is OutfitChoices)?.Id : null;

    /// <summary>The row of a layer, wherever it is in the tree; null when the project has no such layer.</summary>
    public LayerRow? Row(string id) => Sections.SelectMany(Rows).FirstOrDefault(r => r.Id == id);

    /// <summary>Opens a layer's settings with one setting focused.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="highlight">The anchor key of the setting to focus; the settings open with none focused when no setting carries it.</param>
    /// <returns>False when the project has no such layer or the layer has no settings to open.</returns>
    public async Task<bool> OpenSettingsAsync(string layer, string? highlight)
    {
        if (_session()?.Project.Layers.FirstOrDefault(l => l.Id == layer) is not { } found)
        {
            return false;
        }
        var opening = found switch
        {
            { Settings: MeshPatching } => _pgPatcher?.ChooseAsync(layer, highlight),
            { Settings: BehaviorPatching } => _pandora?.ChooseAsync(layer, highlight),
            { Settings: LipChoices } => _lips?.ChooseAsync(layer, highlight),
            { Settings: VoiceChoices } => _synth?.ChooseAsync(layer, highlight),
            { Settings: DerivedSettings { Kind: DerivedLayer.RestoredFields } } => _derived?.ChooseAsync(layer, highlight),
            _ when Previsibine.PrevisRunner.Made(found) => _previs?.ChooseAsync(layer, highlight),
            _ => _lod?.Of(found)?.ChooseAsync(layer, highlight),
        };
        if (opening is null)
        {
            return false;
        }
        await opening.ConfigureAwait(true);
        return true;
    }

    /// <summary>The command adding a derived layer of the kind.</summary>
    public ReactiveCommand<Unit, Unit> AddDerived(DerivedLayer kind) => kind switch
    {
        DerivedLayer.MergedLists => AddMergedLists,
        DerivedLayer.RestoredFields => AddRestoredFields,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>The command adding a layer of the tool.</summary>
    public ReactiveCommand<Unit, Unit> AddTool(ToolKind tool) => tool switch
    {
        ToolKind.DynDolod => AddDynDolod,
        ToolKind.GrassCache => AddGrass,
        ToolKind.XLodGen => AddTerrain,
        ToolKind.EasyLodF4 => AddEasyLodF4,
        ToolKind.Lodlite => AddLodlite,
        ToolKind.Pandora => AddPandora,
        ToolKind.PgPatcher => AddPgPatcher,
        ToolKind.LipGenerator => AddLips,
        ToolKind.XVaSynth => AddSynth,
        ToolKind.BodySlide => AddBodySlide,
        ToolKind.Custom => AddProgram,
        ToolKind.Previsibine => AddPrevis,
        _ => throw new ArgumentOutOfRangeException(nameof(tool), tool, null),
    };

    private DynDolod.ILodRunner? LodOf(LayerRow row) => _lod?.Of(_session()?.Project.Layers.FirstOrDefault(l => l.Id == row.Id));

    private async Task BuildsAsync(ProjectSession session, IReadOnlyList<LayerRow> rows, CancellationToken cancel)
    {
        if (rows.Count == 0 || _bodySlide is null || _pgPatcher is null || _pandora is null || _lod is null || _builders is not { } builders)
        {
            return;
        }
        var (found, sizes) = await Task.Run(() => (builders.States(session), session.BuiltSizes()), cancel).ConfigureAwait(true);
        if (cancel.IsCancellationRequested)
        {
            return;
        }
        _builds.Clear();
        _built.Clear();
        foreach (var row in rows)
        {
            if (row.HasBuiltFiles = sizes.GetValueOrDefault(row.Id).Files > 0)
            {
                _built.Add(row.Id);
            }
            row.Build = found.GetValueOrDefault(row.Id);
            if (row.Build is { } build)
            {
                _builds[row.Id] = build;
            }
        }
    }

    // a masked layer's unused entries take a replay of the layers below it, so this too is worked out off the UI thread
    private async Task UnusedAsync(ProjectSession session, IReadOnlyList<LayerRow> rows, CancellationToken cancel)
    {
        if (rows.Count == 0)
        {
            return;
        }
        IReadOnlyList<(string Layer, int Overridden, int UnusedMask, int ReadOtherwise)> found;
        try
        {
            found = await Task.Run(() => session.Unused([.. rows.Select(r => r.Id)], cancel), CancellationToken.None).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        if (cancel.IsCancellationRequested)
        {
            return;
        }
        foreach (var (row, (_, edits, mask, otherwise)) in rows.Zip(found))
        {
            List<string> parts = [];
            if (edits > 0)
            {
                parts.Add(Formats.Format(Formats.LayersOverriddenEdits, edits));
            }
            if (mask > 0)
            {
                parts.Add(Formats.Format(Formats.LayersUnusedMask, mask));
            }
            row.Unused = parts.Count > 0 ? Punctuation.List(parts) : null;
            _unused[row.Id] = row.Unused;
            row.Misread = otherwise > 0 ? Formats.Format(Formats.LayersReadOtherwise, otherwise) : null;
            _misread[row.Id] = row.Misread;
        }
    }

    private static string Reason(StaleReason reason) => reason switch
    {
        StaleReason.Generator => Strings.StaleGenerator,
        StaleReason.LoadOrder => Strings.StaleLoadOrder,
        StaleReason.Records => Strings.StaleRecords,
        StaleReason.Settings => Strings.StaleSettings,
        StaleReason.PluginName => Strings.StalePluginName,
        _ => Strings.StaleFiles,
    };

    private async Task<string?> Named(string title, string start)
    {
        var asked = new EditValueViewModel(title, EditValueKind.Typed, []) { Text = start };
        return await AskName.AskAsync(asked).ConfigureAwait(true) && asked.Text.Trim() is { Length: > 0 } name ? name : null;
    }

    private Task Edit(Func<Project, Project> change) => Change((s, p) => s.Edit(change, p));

    private Task Change(Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult> change)
    {
        Error = null;
        return _session() is null ? Task.CompletedTask : _change(change);
    }

    /// <summary>Reads the layers again, as when the project opens.</summary>
    public void Refresh()
    {
        var session = _session();
        var project = session?.Project ?? _project();
        var byId = project.Layers.ToDictionary(l => l.Id, StringComparer.Ordinal);
        OffersLod = session is not null && DynDolod.LodRunner.Makes(session);
        OffersEasyLodF4 = session is not null && DynDolod.EasyLodF4Runner.Makes(session);
        OffersLips = session is not null && LipSync.LipRunner.Makes(session);
        OffersSynth = session is not null && VoiceSynth.SynthRunner.Makes(session);
        OffersPandora = session is not null && Pandora.PandoraRunner.Patches(session);
        OffersPgPatcher = session is not null && PgPatcher.PgPatcherRunner.Patches(session);
        OffersPrevis = session is not null && Previsibine.PrevisRunner.Builds(session);
        Targets = session is null ? [] : WriterText.Targets(session.Patchers.Writers);
        LayerTreeRow Row(StackItem item) => item switch
        {
            LayerItem l when byId.TryGetValue(l.Layer, out var layer) =>
                new LayerRow(layer.Id, layer.Name, layer.Target, session?.ActiveLayer == layer.Id, l.Enabled, (id, on) => Edit(p => LayerOperations.SetEnabled(p, id, on)).Watched())
                {
                    Run = layer.Run,
                    Stale = layer.Run is null ? null : _staleness.GetValueOrDefault(layer.Id),
                    Health = _health.GetValueOrDefault(layer.Id),
                    Builds = _builders?.Builds(layer) ?? false,
                    IsBodySlide = layer.Settings is OutfitChoices,
                    IsPgPatcher = layer.Settings is MeshPatching,
                    IsPandora = layer.Settings is BehaviorPatching,
                    IsLips = layer.Settings is LipChoices,
                    IsSynth = layer.Settings is VoiceChoices,
                    IsRestoredFields = layer.Settings is DerivedSettings { Kind: DerivedLayer.RestoredFields },
                    IsNpcAppearance = layer.Settings is NpcFaceChoices,
                    IsDynDolod = layer.Settings is LodSettings,
                    IsTerrain = layer.Settings is TerrainSettings,
                    IsGrass = layer.Settings is GrassSettings,
                    IsEasyLodF4 = layer.Settings is EasyLodF4Settings,
                    IsLodlite = layer.Settings is LodliteSettings,
                    Build = !layer.Builds ? null : _builds.GetValueOrDefault(layer.Id),
                    HasBuiltFiles = _built.Contains(layer.Id),
                    Unused = _unused.GetValueOrDefault(layer.Id),
                    Misread = _misread.GetValueOrDefault(layer.Id),
                    Generator = layer.Run is { } made ? session?.GeneratorOf(made) : null,
                    Detail = layer.Run is { } run && session?.ContentOf(layer.Id) is var (records, edits)
                        ? Formats.Format(Formats.LayersRunDetail, run.Ran.LocalDateTime, records.Count, edits)
                        : null,
                },
            FolderItem f => new FolderRow(f.Id, f.Name) { Children = [.. f.Items.Select(Row)], Expansion = _expansion },
            _ => throw new ArgumentException($"No row for {item}", nameof(item)),
        };
        var sections = (session?.LayerSections(project) ?? LayerSections.Of(project, null, [])).Reverse().ToList();
        if (session is null)
        {
            Sections =
            [
                .. sections.Select(s => new LayerSectionRow(s.Target, WriterText.Target(s.Target, []))
                {
                    Children = [.. s.Items.Reverse().Select(Row)],
                    Expansion = _expansion,
                }),
            ];
            return;
        }
        if (!ReferenceEquals(_installedFor, session))
        {
            (_installedFor, _installed) = (session, []);
        }
        Sections =
        [
            .. sections.Select(s => WithInstalled(new LayerSectionRow(
                s.Target, WriterText.Target(s.Target, session.Writers), Targets.FirstOrDefault(t => t.Target == s.Target))
            {
                Children = [.. s.Items.Reverse().Select(Row)],
                Expansion = _expansion,
            }, session, s)),
        ];
        var refresh = ++_refreshes;
        InstalledFound = Task.Run(() => sections.Select(s => (s.Target, Found: session.InstalledAround(s))).ToList()).ContinueWith(
            t =>
            {
                if (refresh != _refreshes || !ReferenceEquals(_installedFor, session))
                {
                    return;
                }
                if (t.Exception is { } failed)
                {
                    UnwatchedFailures.Handler.OnNext(failed.GetBaseException());
                }
                else if (t.Result.Any(f => !Same(_installed.GetValueOrDefault(f.Target)?.Files, f.Found)))
                {
                    var byTarget = sections.ToDictionary(s => s.Target, StringComparer.Ordinal);
                    foreach (var (target, found) in t.Result)
                    {
                        _installed[target] = new(found, Installed(session, byTarget[target], found));
                    }
                    Sections = [.. Sections.Select(row => byTarget.TryGetValue(row.Target, out var section) ? WithInstalled(row, session, section) : row)];
                }
            },
            TaskScheduler.FromCurrentSynchronizationContext());
        _staleRequests.OnNext(Unit.Default);
    }

    /// <summary>Ends once the installed files are found for the layers as last read.</summary>
    public Task InstalledFound { get; private set; } = Task.CompletedTask;

    /// <summary>Ends once the staleness last asked for is worked out; at once when it waits for the panel to be in view.</summary>
    public Task StaleFound { get; private set; } = Task.CompletedTask;

    /// <summary>Whether the panel is in view; which generated layers are stale is worked out only then.</summary>
    public bool IsShown
    {
        get;
        set
        {
            if (value != field)
            {
                field = value;
                if (value && _staleWanted)
                {
                    _staleRequests.OnNext(Unit.Default);
                }
            }
        }
    } = true;

    // the section with its installed files around its layers, the top of the list the last read; the plugins' section with the load order at once
    private LayerSectionRow WithInstalled(LayerSectionRow row, ProjectSession session, LayerSection section)
    {
        if (!_installed.TryGetValue(section.Target, out var known))
        {
            if (section.Target != EspWriter.Id)
            {
                return row;
            }
            _installed[section.Target] = known = new(([], []), Installed(session, section, ([], [])));
        }
        return new LayerSectionRow(row.Target, row.Name, row.Adds)
        {
            Children = [.. known.Rows.Above, .. row.Children.Where(c => c is not InstalledRow), .. known.Rows.Below],
            Expansion = _expansion,
        };
    }

    // the rows of the installed files around a section's layers, kept while what is installed stays the same
    private (LayerTreeRow[] Above, LayerTreeRow[] Below) Installed(
        ProjectSession session, LayerSection section, (IReadOnlyList<Core.Import.RuleFile> Below, IReadOnlyList<Core.Import.RuleFile> Above) installed)
    {
        static IReadOnlyList<LayerTreeRow> Files(IEnumerable<string> files) => [.. files.Select(f => new InstalledFileRow(f))];
        static IEnumerable<string> Named(IEnumerable<Core.Import.RuleFile> files) => files.Select(f => f.Mod is { } mod ? Punctuation.Labeled(mod, f.Path) : f.Path);
        InstalledRow Installed(string name, string where, IReadOnlyList<LayerTreeRow> files) =>
            new(name, $"{section.Target}/{where}") { Children = files, Expansion = _expansion };
        LayerTreeRow[] above = installed.Above.Count > 0 ? [Installed(Strings.LayersInstalledAfter, "after", Files(Named(installed.Above)))] : [];
        LayerTreeRow[] below = section.Target == EspWriter.Id
            ? [Installed(Strings.LayersLoadOrder, "before", Files(session.Records.Data.LoadOrder.Active.Select(p => p.ModKey.FileName.String).Reverse()))]
            : installed.Below.Count > 0 ? [Installed(installed.Above.Count > 0 ? Strings.LayersInstalledBefore : Strings.LayersInstalled, "before", Files(Named(installed.Below)))]
            : [];
        return (above, below);
    }

    private static bool Same(
        (IReadOnlyList<Core.Import.RuleFile> Below, IReadOnlyList<Core.Import.RuleFile> Above)? known,
        (IReadOnlyList<Core.Import.RuleFile> Below, IReadOnlyList<Core.Import.RuleFile> Above) found) =>
        known is { } was && was.Below.SequenceEqual(found.Below) && was.Above.SequenceEqual(found.Above);

    private static string NameOf(ProjectSession session, string target) => WriterText.Target(target, session.Patchers.Writers);

    private static bool Contains(LayerTreeRow row, string id) =>
        row.Children.Any(c => (c is LayerRow l && l.Id == id) || (c is FolderRow f && (f.Id == id || Contains(f, id))));
}

/// <summary>What is installed around a section's layers, and its rows.</summary>
internal sealed record InstalledAround(
    (IReadOnlyList<Core.Import.RuleFile> Below, IReadOnlyList<Core.Import.RuleFile> Above) Files, (LayerTreeRow[] Above, LayerTreeRow[] Below) Rows);

/// <summary>Where a dragged layer goes relative to the row it is dropped on.</summary>
internal enum LayerDrop
{
    Above,
    Below,
    Into,
}
