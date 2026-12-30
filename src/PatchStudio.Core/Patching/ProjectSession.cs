// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Export;
using PatchStudio.Core.Logging;
using PatchStudio.Core.MeshShape;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Placement;

namespace PatchStudio.Core.Patching;

/// <summary>An open project over its modlist: actions with undo, the Edits they replay to, and export.</summary>
/// <remarks>Members are safe to call from any thread.</remarks>
public sealed class ProjectSession
{
    // the catalog of every type last read
    private RecordCatalog? _all;
    private readonly SessionRecords _records;
    private readonly SessionHistory _history;
    private readonly SessionExport _export;
    private readonly RuleIntake _intake;
    // null when the session does not measure mesh shape
    private readonly Lazy<SessionMeshShape>? _meshShape;
    private readonly Caching.RecordTypesCache _recordTypes;
    // which record types frameworks reading across records may leave otherwise below than live, by the layers below
    private readonly BuiltFiles _built = new();
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<SessionFrameworks, System.Runtime.CompilerServices.ConditionalWeakTable<LayersBelow, ReadersApart>> _readersApart = [];
    private readonly ReadBack _readBack = new();
    private readonly Opening _opening;

    /// <summary>Loads the modlist's data and opens the project on it.</summary>
    /// <param name="source">The modlist's data folder.</param>
    /// <param name="project">The project as saved.</param>
    /// <param name="folder">The project's folder.</param>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="progress">Told each step as it starts.</param>
    /// <param name="options">Whether mesh shape is measured and which patchers suggest; <see cref="SessionOptions.Default"/> when null.</param>
    /// <param name="working">Told the work runtime layers do over many records, then null once done.</param>
    public static ProjectSession Open(
        DataSource source, Project project, string folder, IEnumerable<IPatcher> patchers, IProgress<OpenStage>? progress = null, SessionOptions? options = null,
        IProgress<RuntimeWork?>? working = null)
    {
        // Mutagen's first mod of a game takes a second to set up, which needs nothing from the data
        _ = Task.Run(() => RecordKinds.For(source.Release));
        var stages = new OpenStageLog(progress, Log.For("Opening"));
        var (data, installed) = WithoutOutput(GameData.Load(source, stages), project);
        var session = new ProjectSession(data, project, folder, patchers, stages, options, working, installed);
        stages.Done();
        return session;
    }

    /// <summary>Whether an active plugin's file is no longer as the session read it.</summary>
    public bool PluginsChanged => InputFingerprints.PluginsNow(Modlist.Data) != InputFingerprints.PluginsRead(Modlist.Data);

    /// <summary>Reads the modlist again as the project would open on it.</summary>
    /// <param name="now">Where the modlist's files are now.</param>
    internal ModlistReading ReadAgain(DataSource now)
    {
        var (data, output) = WithoutOutput(Modlist.Data.ReadAgain(now), Project);
        return Compared(data, output);
    }

    /// <summary>The modlist read again for another session on the project, as it differs from this one's.</summary>
    internal ModlistReading Compared(GameData data, InstalledOutput? output) => new(data, output, ModlistChanges.Between(Modlist.Data, data));

    /// <summary>The project opened on the modlist read again, with its undo and redo, this session left as it is until <see cref="HandOver"/>.</summary>
    /// <param name="reading">What <see cref="ReadAgain"/> gave.</param>
    /// <param name="progress">Told each step as it starts.</param>
    internal ProjectSession On(ModlistReading reading, IProgress<OpenStage>? progress)
    {
        // the next one reads both as it opens
        KeepRecordTypes();
        if (_meshShape is { IsValueCreated: true } meshShape)
        {
            meshShape.Value.SaveAddedValues();
        }
        return new ProjectSession(_opening, reading.Data, reading.Output, _history.Marked(), progress);
    }

    /// <summary>Gives the project over to a session <see cref="ModlistSwitch"/> opened on the modlist read again, with every change made since, and lets go
    /// of what this one holds; a failure leaves this one as it was. After it this session takes no change, but for where forms stand in plugins, which it
    /// passes on.</summary>
    /// <param name="next">The session.</param>
    public void HandOver(ProjectSession next)
    {
        ArgumentNullException.ThrowIfNull(next);
        _history.HandOver(next._history);
        next.BuiltFolder ??= BuiltFolder;
        if (_meshShape is { IsValueCreated: true } meshShape)
        {
            meshShape.Value.Retire();
        }
        Close();
    }

    private static (GameData Data, InstalledOutput? Output) WithoutOutput(GameData data, Project project) =>
        InstalledOutput.Find(data, project.OutputName(EspWriter.Id), project.Id) is { } installed ? (data.Excluding(installed.Mods), installed) : (data, null);

    /// <param name="data">The modlist's data.</param>
    /// <param name="project">The project as saved.</param>
    /// <param name="folder">The project's folder.</param>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="progress">Told each step as it starts.</param>
    /// <param name="options">Whether mesh shape is measured and which patchers suggest; <see cref="SessionOptions.Default"/> when null.</param>
    /// <param name="working">Told the work runtime layers do over many records, then null once done.</param>
    /// <param name="output">The installed copy of the project's plugin left out of <paramref name="data"/>; null for none.</param>
    public ProjectSession(
        GameData data, Project project, string folder, IEnumerable<IPatcher> patchers, IProgress<OpenStage>? progress = null, SessionOptions? options = null,
        IProgress<RuntimeWork?>? working = null, InstalledOutput? output = null)
        : this(new Opening(folder, [.. patchers], options ?? SessionOptions.Default, working), data, output, new(project, LayerOperations.FirstActive(project), [], []), progress)
    {
    }

    private ProjectSession(Opening opening, GameData data, InstalledOutput? output, ProjectHistory.HistoryMark history, IProgress<OpenStage>? progress)
    {
        _opening = opening;
        var (_, installed, options, working) = opening;
        Installed = output;
        BuiltFolder = output?.Built;
        progress?.Report(OpenStage.ReadingRecordTypes);
        // kept for the modlist the project is bound to, which a project without one has not
        var caches = options.Caches is { } root && options.Modlist != Guid.Empty ? Path.Combine(root, options.Modlist.ToString("N")) : null;
        Records = new RecordResolver(data, RecordKinds.For(data.Source.Release), caches is null ? null : Path.Combine(caches, "references.bin"),
            caches is null ? null : Path.Combine(caches, "links.bin"));
        var usage = new KeywordUsage(Records);
        var quests = new QuestLinks(Records);
        RecordKind[] carriers = [.. Records.Kinds.Where(k => k.Name is "ObjectEffect" or "Spell" or "MagicEffect")];
        var effects = new EffectKeywords(key => Records.ResolveAmong([key], carriers).GetValueOrDefault(key)?.Record);
        var editorIds = new EditorIdIndex(data, Records.Kinds);
        _meshShape = options.MeshShape ? new(() => new SessionMeshShape(this, values: caches is null ? null : Path.Combine(caches, "mesh-shape.bin"))) : null;
        Modlist = new ModlistContext(
            data, Records.Catalog(Records.Kind("Keyword")), _meshShape is { } meshShape ? () => meshShape.Value : null, usage.On, effects, Records.IsRecordType, editorIds.Named,
            LoadOrderRecord, Records.LinkValues, Placement, Records.FormsOf, options.OffersMissing, b => Records.ReferencesAsync().Result.Of(b).Count, quests.Of,
            () => UnresolvedLinks.Of(data, Records.LinksAsync().Result), [.. Records.Kinds, .. Records.PlacedKinds], () => Patchers.RuntimeLayers,
            options.OutsideRuns is { } outside ? () => outside(data) : null, options.FieldNames, options.BodySlideBuilds is { } built ? () => built(data) : null,
            () => Records.ReferencesAsync().Result, deleted => DeletedNavmeshes.Of(Records, deleted));
        // read ahead, off the session's thread
        _ = Task.Run(() =>
        {
            usage.On("Armor");
            usage.On("Weapon");
        });
        var races = Records.Kind("Race");
        Skeletons = new Skeletons(Modlist.OpenFile, data.Source.Release, () => Records.Records(races, Records.Catalog(races).Records).Values.SelectMany(ModelFiles.SkeletonsOf));
        _recordTypes = new Caching.RecordTypesCache(caches is null ? null : Path.Combine(caches, "record-types.bin"));
        _records = new SessionRecords(Records, Modlist, _recordTypes.Read(), () => Replay);
        List<IPatcher> offered =
        [
            .. installed,
            .. options.MeshSiblings is { } words
                ? [new MeshSiblingsPatcher(words.Patcher, new MeshSiblingsRecipe(words, new MeshSiblings(Records), () => Patchers, () => Replay))]
                : Array.Empty<IPatcher>(),
        ];
        progress?.Report(OpenStage.OpeningPatchers);
        _history = new SessionHistory(
            history, _records, Modlist, edits => SessionFrameworks.Open(offered, Modlist, options.QuietPatchers, working, _records.Of, edits, history.Current.PluginsOnly, () => _records.CreatedNow), options.UndoLimit,
            () => Writers, options.Tools);
        _export = new SessionExport(data, Records, Modlist, _records, () => _history.State, FilesOf);
        _intake = new RuleIntake(_records, Modlist, () => Patchers);
        progress?.Report(OpenStage.Replaying);
        _history.Start();
        if (caches is not null)
        {
            // read or built in the background, so placed references are ready before they are asked for
            _ = Records.ReferencesAsync();
        }
        if (_meshShape is { } measuring)
        {
            // what the first armor measured waits on, each side by side: every race's skeleton, read from every plugin with races, the ray tracer's
            // device and the player race's bodies
            _ = Task.Run(() => Skeletons.Races.Count());
            _ = Task.Run(() => Untrusted.Try(() => Tracer.Name));
            _ = Task.Run(() => Untrusted.Run(() =>
            {
                measuring.Value.Prepare();
                return true;
            }));
        }
    }

    // what every session on the project is opened with, whatever its modlist
    private sealed record Opening(string Folder, IReadOnlyList<IPatcher> Patchers, SessionOptions Options, IProgress<RuntimeWork?>? Working);

    /// <summary>A DynDOLOD layer's settings as its run takes them, as <see cref="SessionOptions.LodAsRun"/> tells.</summary>
    /// <param name="settings">The layer's own.</param>
    public Contract.Projects.LodSettings? LodAsRun(Contract.Projects.LodSettings settings) => _opening.Options.LodAsRun?.Invoke(settings);

    /// <summary>The project's folder.</summary>
    public string Folder => _opening.Folder;

    /// <summary>Where files of layers made now are kept until the project is saved, in its folder so saving only renames them.</summary>
    public string LayerRoot => Path.Combine(Folder, ProjectFolder.RunsFolder);

    /// <summary>What builds of its layers kept, whether or not they still do; null without a cache folder.</summary>
    public Caching.BuildData? BuildData => _opening.Options.Caches is { } caches ? new(caches, Project.Id) : null;

    /// <summary>The folder a layer's build keeps what its next can use in; null when it is to keep nothing.</summary>
    /// <param name="layer">The layer's ID; null for one that is still to be made.</param>
    public string? KeptOf(string? layer) => Project.CacheBuildData ? BuildData?.Of(layer) : null;

    /// <summary>Deletes what builds kept that no layer's next build is to use.</summary>
    /// <param name="project">The project as it now is.</param>
    public void DropBuildData(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (project.CacheBuildData)
        {
            BuildData?.KeepOnly(project.Layers.Select(l => l.Id));
        }
        else
        {
            BuildData?.Clear();
        }
    }

    /// <summary>Lets go of layers' files no project folder has; the session is not to be changed after.</summary>
    public void Close() => _history.Close();

    public RecordResolver Records { get; }

    /// <summary>Where to hand out the modlist's items, read on first use.</summary>
    public ItemPlaces Places => LazyInitializer.EnsureInitialized(ref field, () => new ItemPlaces(Records));

    public ModlistContext Modlist { get; }

    /// <summary>Keeps the type of every record found so far in the modlist's cache, so the next session on it looks for each there first.</summary>
    public void KeepRecordTypes() => _recordTypes.Keep(_records.FoundTypes());

    /// <summary>Forgets what the session keeps between sessions, in memory and on disk, so none of it is written back once the cache folder is cleared.</summary>
    public void ForgetKept()
    {
        if (_meshShape is { IsValueCreated: true } meshShape)
        {
            meshShape.Value.ClearValues();
        }
    }

    /// <summary>The references among these whose cells' precombined meshes hide changes to how they look: built into them, and not built again with the
    /// project's Edits by its previs layer.</summary>
    /// <param name="references">The references.</param>
    public IReadOnlyList<IndexedReference> PrecombinedOf(IEnumerable<IndexedReference> references) => Hidden(Precombined.Of(references));

    /// <inheritdoc cref="PrecombinedOf(IEnumerable{IndexedReference})"/>
    public IReadOnlyList<IndexedReference> PrecombinedOf(IReadOnlyCollection<FormKey> references) => Hidden(Precombined.Of(references));

    private IReadOnlyList<IndexedReference> Hidden(IReadOnlyList<IndexedReference> references)
    {
        var state = _history.State;
        return references.Count == 0 || BuildOf(state) is not { } build ? references
            : [.. references.Where(r => !build.Cells.Contains(r.Cell)
                || state.Replay.EditsOn[r.Reference].Any(e => Patching.PrecombinedEdits.ChangesLook(e.Edit.Change) && e.Origin.Own()?.Layer is { } layer && !build.Layers.Contains(layer)))];
    }

    /// <summary>The previs layer whose files the game loads, the topmost enabled one; null for none.</summary>
    public RulesLayer? PrevisLayer => PrevisLayerOf(_history.State);

    private static RulesLayer? PrevisLayerOf(SessionState state) => state.Project.Enabled(state.Frameworks.Order).LastOrDefault(l => l.Tool == Contract.Projects.ToolKind.Previsibine);

    // null once the layer is stale, when what it built may not be what the project's Edits make
    private PrevisBuild? BuildOf(SessionState state) =>
        PrevisLayerOf(state) is { Run: { } run } layer && !StalenessOf(state, layer.Id, run).Stale
            ? PrevisBuild.Of(layer, LayerOperations.Below(state.Project, layer.Id, state.Frameworks.Order).Enabled(state.Frameworks.Order)
                .Where(l => l.Framework is null).Select(l => l.Id).ToHashSet(StringComparer.Ordinal))
            : null;

    // each plugin's cells are read once
    private PrecombinedReferences Precombined => LazyInitializer.EnsureInitialized(ref field, () => new PrecombinedReferences(Records));

    /// <summary>The data folder's skeletons, each read once.</summary>
    public Skeletons Skeletons { get; }

    public PatcherSessions Patchers => _history.State.Frameworks.Patchers;

    /// <summary>The built-in plugin writer, then those the patchers contribute.</summary>
    public IReadOnlyList<IWriter> Writers => _export.Writers;

    /// <summary>The patchers offering runtime layers, found without reading their files, to take rule files in from.</summary>
    public IReadOnlyList<PatcherManifest> RuleSources => _history.State.Frameworks.RuleSources;

    /// <summary>The installed rule lines runtime frameworks do not reproduce, per layer and kind of reason.</summary>
    public IReadOnlyList<FrameworkLinesUnread> BaselineProblems => _history.State.Frameworks.BaselineProblems;

    /// <summary>The runtime frameworks the editor runs, by name, in the order they patch.</summary>
    public IReadOnlyList<string> Frameworks => _history.State.Frameworks.Names;

    /// <summary>What each of the records carries once runtime frameworks and then the project's Edits apply: keywords, Traits and the frameworks changing it.</summary>
    /// <param name="kind">The records' type.</param>
    /// <param name="records">The records.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    public RecordFacts FactsOn(RecordKind kind, IReadOnlyList<RecordSummary> records, CancellationToken cancel = default)
    {
        var state = _history.State;
        var all = kind.IsAll ? _all ?? Catalog(kind) : null;
        RecordKind Own(RecordSummary r) => all?.KindOf(r) ?? kind;
        Dictionary<RecordKind, bool> known = [];
        // a type a Trait or a runtime framework can take; of the others, only those carrying keywords hold anything, as their plugins give it
        bool Taken(RecordKind type) => known.TryGetValue(type, out var taken) ? taken : known[type] =
            state.Frameworks.Patchers.Traits.Any(t => t.Trait.RecordTypes is not { } types || types.Contains(type.Name))
            || state.Frameworks.Runtime.Layers.Any(l => l.Info.Types is not { } types || types.Contains(type.Name));
        List<RecordSummary> full = [], plain = [];
        foreach (var record in records)
        {
            if (Taken(Own(record)) || record.Plugin == ProjectRecords.Plugin || state.Replay.AllOn.Contains(record.FormKey))
            {
                full.Add(record);
            }
            else if (Own(record).Keyworded)
            {
                plain.Add(record);
            }
        }
        var facts = RecordFacts.Of(state.Frameworks.Patchers, state.Replay, Contexts(kind, full), Modlist, r => RuntimeEffects(state, r), r => EffectiveOf(state, r),
            r => state.Frameworks.Runtime.Rolling(r, state.Replay.EditsOn), cancel);
        if (plain.Count == 0)
        {
            return facts;
        }
        var keywords = facts.Keywords.ToDictionary();
        foreach (var (form, given) in Records.Keywords(plain.GroupBy(Own).Select(g => (g.Key, (IEnumerable<RecordSummary>)g))))
        {
            keywords[form] = given.Select(Modlist.KeywordEditorId).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        return facts with { Keywords = keywords };
    }

    /// <summary>What runtime frameworks do to the record.</summary>
    public IReadOnlyList<AppliedEdit> Baseline(IRecordContext record) => RuntimeEffects(_history.State, record);

    /// <summary>What Recipes suggest for records and what taking it means, as <see cref="RunRecipes(IReadOnlyList{IRecordContext}, SuggestionAsk, IProgress{int}?, string?, CancellationToken)"/>.</summary>
    public RecipeRun RunRecipes(IReadOnlyList<IRecordContext> records, SuggestionAsk ask, CancellationToken cancel = default) => RunRecipes(records, ask, null, null, cancel);

    /// <summary>What Recipes suggest for records and what taking it means, on the project as it stands.</summary>
    /// <param name="records">The records, read through <see cref="Contexts"/>.</param>
    /// <param name="ask">Which Recipes, and how.</param>
    /// <param name="done">Told how many records the Recipes are done with each time they are done with one, from the thread that asked them.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    /// <param name="again">The generated layer run again, asked about and whose inputs count as the layers below it leave the records; null for a new
    /// run, asked about on the project as it stands and whose inputs count the layers up to the active one.</param>
    public RecipeRun RunRecipes(IReadOnlyList<IRecordContext> records, SuggestionAsk ask, IProgress<int>? done, string? again = null, CancellationToken cancel = default)
    {
        var state = _history.State;
        var view = ViewOf(state, Counting(state, again));
        var recorder = new InputRecorder(view);
        foreach (var type in records.Select(r => r.RecordType).Distinct(StringComparer.Ordinal))
        {
            recorder.Type(type);
        }
        var run = RecipeRuns.Run(
            state.Frameworks.Patchers, view.Below.Of(records.Select(r => r.FormKey)), records, recorder, view.Baseline, ask with { Dismissed = state.Project.Dismissals }, done,
            ask.Running ? new RunRecords(state.Project, Modlist.Release, again) : null, cancel);
        // a patcher reads files through its own modlist whenever it likes, so every file the run's patchers have read counts
        List<FileReads> files = [recorder.Read, .. ask.Recipes.Select(r => r.Patcher.Id).Distinct().Select(state.Frameworks.Patchers.ReadBy).OfType<FileReads>()];
        var counted = Counted(state, again);
        var types = Types(recorder.Types, again is null ? null : state.Project.Layers.FirstOrDefault(l => l.Id == again)?.Run?.Inputs.Below);
        return run with
        {
            Inputs = new RunInputs(
                BelowOf(state, counted, types),
                files.SelectMany(r => r.Files).Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(f => f, f => InputFingerprints.File(Modlist, f), StringComparer.OrdinalIgnoreCase),
                files.SelectMany(r => r.Listings).Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(f => f, f => InputFingerprints.Listing(Modlist, f), StringComparer.OrdinalIgnoreCase),
                records.Select(r => r.FormKey).ToHashSet()),
        };
    }

    // the types a run read, with those its layer's last run read when it is run again; every type when that one read every type
    private static HashSet<string>? Types(IEnumerable<string> read, BelowInputs? before) =>
        before is { Types: null } ? null : new HashSet<string>(before?.Types is { } was ? read.Concat(was) : read, StringComparer.Ordinal);

    // the enabled layers a run counts, in game order
    private static List<string> Counted(SessionState state, string? again) => [.. LayerOperations.ReadBy(state.Project, again, state.ActiveLayer, state.Frameworks.Order).Enabled(state.Frameworks.Order).Select(l => l.Id)];

    private BelowInputs BelowOf(SessionState state, IReadOnlyList<string> layers, IReadOnlySet<string>? types) =>
        new(types, InputFingerprints.PluginsRead(Modlist.Data), state.Frameworks.RuleFilesPrint(types), state.Replay.LayerPrints.Below(layers, types));

    /// <summary>Every rule the runtime frameworks have installed, in the order they patch, each with its framework, mod and line.</summary>
    public IReadOnlyList<RecordRule> InstalledRules() => _history.State.Frameworks.InstalledRules();

    /// <summary>How many installed rules test NPCs for each group, the most tested first.</summary>
    public IReadOnlyList<(Contract.Rules.NpcGroup Group, int Rules)> NpcGroups() => _history.State.Frameworks.NpcGroups();

    /// <summary>Every installed rule file, in the order the frameworks patch; files a patcher cannot read are left out.</summary>
    /// <param name="patcher">The ID of the one patcher whose files to read; every patcher's when null.</param>
    public IReadOnlyList<Import.RuleFile> RuleFiles(string? patcher = null) => _history.State.Frameworks.RuleFiles(patcher);

    /// <summary>The rule files in a folder laid out as a data folder, read by every framework as if installed, in the order the frameworks patch.</summary>
    /// <param name="folder">The folder on disk; its name stands for the files' mod.</param>
    public IReadOnlyList<Import.RuleFile> RuleFilesIn(string folder) => _history.State.Frameworks.RuleFilesIn(folder);

    /// <summary>The rule files of the ones picked that one patcher reads, as if installed at their data paths; a file it reads nothing from is left out.</summary>
    /// <param name="patcher">The patcher's ID.</param>
    /// <param name="placed">The file on disk at each data path, as <see cref="Import.RuleFilePlacing"/> or the user placed it.</param>
    public IReadOnlyList<Import.RuleFile> RuleFilesPicked(string patcher, IReadOnlyDictionary<string, string> placed) =>
        _history.State.Frameworks.RuleFilesPicked(patcher, placed);

    /// <summary>Where a patcher's frameworks read rule files; null when it reads none a user could pick or is not open.</summary>
    /// <param name="patcher">The patcher's ID.</param>
    public Contract.RuleFilePlaces? RuleFilePlaces(string patcher) => _history.State.Frameworks.RuleFilePlaces(patcher);

    /// <summary>What an import gave, as a new generated layer reading the files the import read.</summary>
    /// <param name="name">The layer's name.</param>
    /// <param name="generator">The importer, as <see cref="ImportGenerator.Of"/> or <see cref="PluginImportGenerator.Id"/> names it.</param>
    /// <param name="target">The writer whose layer it goes into.</param>
    /// <param name="imported">What the import gave.</param>
    /// <param name="settings">What the importer was given.</param>
    public GeneratedStep ImportStep(string name, string generator, string target, Import.ImportResult imported, IReadOnlyDictionary<string, object>? settings = null)
    {
        ArgumentNullException.ThrowIfNull(imported);
        var run = LayerRun.Imported(generator, settings ?? new Dictionary<string, object>(StringComparer.Ordinal)) with { Inputs = FileInputs(imported.Files) };
        return new GeneratedStep(name, target, run, imported.Actions) { Carried = imported.Stored };
    }

    /// <summary>The files with an added keyword that a Trait adds alone on every record its rule matches become that Trait.</summary>
    /// <param name="files">Files <see cref="RuleFiles"/> listed, in its order.</param>
    /// <param name="progress">The share of the rules worked out so far.</param>
    public IReadOnlyList<Import.RuleFile> Promote(IReadOnlyList<Import.RuleFile> files, IProgress<double>? progress = null) => _intake.Promote(files, progress);

    /// <summary>The files taken in whole, their rules promoted, as a new generated layer per framework.</summary>
    public IReadOnlyList<GeneratedStep> ImportSteps(IReadOnlyList<Import.RuleFile> files) => StepsOf(Promote(files), ImportGenerator.Rules);

    /// <summary>Files whose rules are promoted taken in as a new generated layer per framework, each reading its files.</summary>
    /// <param name="promoted">The files, as <see cref="Promote"/> leaves them.</param>
    /// <param name="generator">What took them in, such as <see cref="ImportGenerator.Rules"/>.</param>
    /// <param name="keep">Whether a change is taken in; every one when null.</param>
    public IReadOnlyList<GeneratedStep> StepsOf(IReadOnlyList<Import.RuleFile> promoted, string generator, Func<Contract.Edits.Change, bool>? keep = null) =>
    [
        .. Import.RuleImport.Steps(promoted, generator, keep).Select(s => s with
        {
            Run = s.Run with { Inputs = FileInputs(s.Run.Settings["files"] is IReadOnlyList<TableRow> rows ? rows.Select(r => r.Cells[0]) : []) },
        }),
    ];

    /// <summary>A print of what the enabled layers assert on records of the types, which changes when that does.</summary>
    /// <param name="types">The record types.</param>
    public string EditsPrint(IReadOnlySet<string> types)
    {
        var state = _history.State;
        return state.Replay.LayerPrints.Below(Counted(state, null), types);
    }

    /// <summary>Whether the generated layer is stale, worked out from what its run read against the modlist and the layers below it now.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <returns>Not stale for a layer made by hand.</returns>
    public Staleness StalenessOf(string layer)
    {
        var state = _history.State;
        return state.Project.Layers.FirstOrDefault(l => l.Id == layer) is { Run: { } run } ? StalenessOf(state, layer, run) : Staleness.Fresh;
    }

    private Staleness StalenessOf(SessionState state, string layer, LayerRun run)
    {
        var inputs = run.Inputs;
        var below = inputs.Below;
        var frameworks = below is not null && state.Frameworks.RuleFilesPrint(below.Types) != below.Frameworks;
        var over = inputs.OverLayers ? InputsBelow(state, layer) : [];
        var files = inputs.Files.Any(f => InputFingerprints.File(Modlist, over, f.Key) != f.Value) || inputs.Listings.Any(f => InputFingerprints.Listing(Modlist, over, f.Key) != f.Value);
        List<StaleReason> reasons =
        [
            .. GeneratorOf(run).Version(run) != run.Version ? [StaleReason.Generator] : Array.Empty<StaleReason>(),
            .. below is not null && InputFingerprints.PluginsNow(Modlist.Data) != below.Plugins ? [StaleReason.LoadOrder] : Array.Empty<StaleReason>(),
            .. below is not null && state.Replay.LayerPrints.Below(Counted(state, layer), below.Types) != below.Layers ? [StaleReason.Records] : Array.Empty<StaleReason>(),
            .. frameworks || files ? [StaleReason.Files] : Array.Empty<StaleReason>(),
            .. LayerSettings.Print(state.Project.Layers.First(l => l.Id == layer)) != inputs.Settings ? [StaleReason.Settings] : Array.Empty<StaleReason>(),
            .. run.Settings.TryGetValue(LayerRun.PluginSetting, out var plugin) && !Equals(plugin, state.Project.PluginName) ? [StaleReason.PluginName] : Array.Empty<StaleReason>(),
        ];
        return new Staleness(reasons);
    }

    // the modlist as Recipes asked about records below a point see it
    private LayerView ViewOf(SessionState state, LayersBelow below) => new(Modlist, below, _records.Known, r => InstalledBelow(state, below, r));

    // what installed frameworks do to the record as the layers below leave every record: as the live replay leaves them for a record whose Edits
    // below are its live ones, unless a framework reading records across that differ can change it
    private IEnumerable<AppliedEdit> InstalledBelow(SessionState state, LayersBelow below, IRecordContext record)
    {
        if (state.Frameworks.Runtime.Layers.Count == 0)
        {
            return [];
        }
        var apart = !below.Whole && (below.Differing.Contains(record.FormKey) || _readersApart.GetValue(state.Frameworks, _ => []).GetValue(below, b => new(state.Frameworks, b, MayBe)).Of(record.RecordType));
        return state.Frameworks.Installed(record, apart ? below.EditsOn : state.Replay.EditsOn);
    }

    // a record the project creates by the type it is made as, any type when it is not made now
    private bool MayBe(FormKey record, string recordType) =>
        record.ModKey == ProjectRecords.Plugin ? _records.Known(record)?.RecordType is not { } type || type == recordType : Modlist.IsRecordType(record, recordType) != false;

    // the layers a run counts: those below the layer run again, or for a new run those through the active one
    private LayersBelow Counting(SessionState state, string? again) => _history.Below(state, LayerOperations.ReadBy(state.Project, again, state.ActiveLayer, state.Frameworks.Order));

    /// <summary>What made a generated layer's run.</summary>
    public IGenerator GeneratorOf(LayerRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return Generators.Of(run.Generator, Patchers, _opening.Options.Tools);
    }

    /// <summary>Records read and found, wherever they are.</summary>
    public IReadOnlyList<IRecordContext> Resolved(IEnumerable<FormKey> records)
    {
        List<FormKey> wanted = [.. records];
        _records.Resolve(wanted);
        return [.. wanted.Select(_records.Known).OfType<IRecordContext>()];
    }

    /// <summary>Runs a generated layer again in place, as one undo step: what the run gave replaces its content.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="step">What running it again gave; its name and target are the layer's.</param>
    /// <param name="progress">Told how far the change is.</param>
    /// <exception cref="ProblemException">With <see cref="LayerCannotExpress"/>: the layer's writer cannot express what the run gives now.</exception>
    public ReplayResult Rerun(string layer, GeneratedStep step, IProgress<ChangeProgress>? progress = null) =>
        _history.Rerun(layer, step, progress);

    /// <summary>The records the layer's Edits reach now, and how many Edits it makes.</summary>
    public (IReadOnlySet<FormKey> Records, int Edits) ContentOf(string layer)
    {
        var state = _history.State;
        var edits = state.Replay.ByLayer[layer].ToList();
        return (edits.Select(e => e.Edit.Target).ToHashSet(), edits.Count);
    }

    /// <inheritdoc cref="Patching.OverriddenEdits"/>
    public IReadOnlyList<AppliedEdit> OverriddenEdits(string layer) => Patching.OverriddenEdits.Of(_history.State.Replay, layer);

    /// <inheritdoc cref="SessionHistory.UnusedMask(string)"/>
    public IReadOnlyList<MaskEntry> UnusedMask(string layer) => _history.UnusedMask(layer);

    /// <summary>For each layer, how many of its Edits a layer above decides again, how many of its mask entries leave nothing out, and on how many
    /// records its framework reads it back from the written file otherwise than its Edits mean, all from one state of the project.</summary>
    /// <param name="layers">The layers' IDs.</param>
    /// <param name="cancel">Stops between layers and records.</param>
    public IReadOnlyList<(string Layer, int Overridden, int UnusedMask, int ReadOtherwise)> Unused(IReadOnlyList<string> layers, CancellationToken cancel)
    {
        var state = _history.State;
        var readBack = _readBack.Otherwise(state, _records.Known, Modlist, cancel);
        var unused = new List<(string, int, int, int)>();
        foreach (var layer in layers)
        {
            cancel.ThrowIfCancellationRequested();
            unused.Add((layer, Patching.OverriddenEdits.Of(state.Replay, layer).Count, _history.UnusedMask(state, layer).Count, readBack?.GetValueOrDefault(layer)?.Count ?? 0));
        }
        return unused;
    }

    /// <summary>Inputs of a layer reading every record as the modlist and the layers below it leave them, as they stand now, such as a Synthesis
    /// patcher's.</summary>
    /// <param name="again">The layer run again; null for a new layer, which reads the layers through the active one.</param>
    public RunInputs NewLayerInputs(string? again = null)
    {
        var state = _history.State;
        return RunInputs.None with { Below = BelowOf(state, Counted(state, again), null) };
    }

    /// <summary>Another once the Edits of the layers a layer reads change on records of some types.</summary>
    /// <param name="again">The layer, which reads those below it.</param>
    /// <param name="types">The types.</param>
    internal string EditsBelow(string again, IReadOnlySet<string> types)
    {
        var state = _history.State;
        return state.Replay.LayerPrints.Below(Counted(state, again), types);
    }

    /// <summary>The enabled Plugin layers a layer reads, written in memory as one plugin, as a Synthesis patcher starts from them.</summary>
    /// <param name="again">The layer run again, which reads those below it; null for a new layer, which reads those through the active one.</param>
    /// <param name="own">Whether what the layer run again made counts too.</param>
    public PluginBelow PluginBelow(string? again = null, bool own = false)
    {
        var state = _history.State;
        var order = state.Frameworks.Order;
        var read = own && again is not null ? LayerOperations.Through(state.Project, again, order) : LayerOperations.ReadBy(state.Project, again, state.ActiveLayer, order);
        var layers = read.Enabled(order).Select(l => l.Id).Select(id => state.Project.Layers.First(l => l.Id == id)).Where(l => l.Framework is null).ToList();
        var plugin = layers.Select(l => l.Id).ToHashSet(StringComparer.Ordinal);
        return _export.PluginOf(
            [.. _history.Below(state, read).All().Where(e => e.Origin.Own()?.Layer is { } layer && plugin.Contains(layer)).Select(e => e.Edit)],
            layers.SelectMany(l => l.Created).Select(c => c.Record).ToHashSet());
    }

    /// <summary>The files besides records the enabled layers a layer reads hold, layer by layer, lowest first: a file of a later one wins.</summary>
    /// <param name="again">The layer run again, which reads those below it; null for a new layer, which reads those through the active one.</param>
    public IReadOnlyList<LayerFiles> FilesBelow(string? again = null) => FilesBelow(_history.State, again);

    private IReadOnlyList<LayerFiles> FilesBelow(SessionState state, string? again) =>
        [.. LayerOperations.ReadBy(state.Project, again, state.ActiveLayer, state.Frameworks.Order).Enabled(state.Frameworks.Order).Select(FilesOf).Where(f => f.Count > 0)];

    // PGPatcher takes over files of outfits below and has missing ones built, so whether those are in the mod tells nothing
    private IReadOnlyList<LayerFiles> InputsBelow(SessionState state, string? again) =>
        state.Project.Layers.FirstOrDefault(l => l.Id == again) is { Settings: MeshPatching }
            ? [.. LayerOperations.ReadBy(state.Project, again, state.ActiveLayer, state.Frameworks.Order).Enabled(state.Frameworks.Order).Where(l => l.Settings is not OutfitChoices).Select(FilesOf).Where(f => f.Count > 0)]
            : FilesBelow(state, again);

    /// <summary>Inputs of reading these files and folders as the modlist and the layers below leave them.</summary>
    /// <param name="files">The files, there or not.</param>
    /// <param name="folders">The folders, with those under them.</param>
    /// <param name="again">The layer run again; null for a new layer, which reads the layers through the active one.</param>
    /// <param name="before">Stamps of files by their path on disk, taken before something other than this session read them; as they stand now when null.</param>
    public RunInputs FileInputsBelow(
        IReadOnlyCollection<string> files, IReadOnlyCollection<string> folders, string? again = null, IReadOnlyDictionary<string, Caching.FileStamp?>? before = null)
    {
        if (before is not null)
        {
            Modlist.Data.Stamped(files.Concat(folders.SelectMany(f => InputFingerprints.FilesOf(Modlist, DataPath.Normalize(f)))), before);
        }
        var below = InputsBelow(_history.State, again);
        static Dictionary<string, string> Printed(IEnumerable<string> paths, Func<string, string> print) =>
            paths.Select(DataPath.Normalize).Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(p => p, print, StringComparer.OrdinalIgnoreCase);
        return RunInputs.None with
        {
            Files = Printed(files, p => InputFingerprints.File(Modlist, below, p)),
            Listings = Printed(folders, p => InputFingerprints.Listing(Modlist, below, p)),
            OverLayers = true,
        };
    }

    /// <summary>Inputs of reading only these files, as their mods and stamps stand now.</summary>
    public RunInputs FileInputs(IEnumerable<string> paths) => InputFingerprints.OfFiles(Modlist, paths);

    /// <summary>How many records the rule matches as the load order leaves them.</summary>
    public int Matching(Contract.Rules.Rule rule) => _intake.Matching(rule);

    /// <summary>The editor IDs of the keywords the load order puts on records of the type, in order.</summary>
    public IReadOnlyList<string> KeywordsUsedOn(string recordType) =>
        [.. (Modlist.KeywordsUsedOn(recordType)?.Keys ?? []).Select(Modlist.KeywordEditorId).OfType<string>().Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>What a rule can test on records of the type beyond keywords and names: the number fields they carry, and whether they take biped slots.</summary>
    public (IReadOnlyList<RecordField> Fields, bool Slots) TestsOn(string recordType)
    {
        // which fields and slots a record has is fixed by its type
        if (Records.FindKind(recordType) is not { } kind || Contexts(kind, [.. Catalog(kind).Records.Take(1)]) is not [var first])
        {
            return ([], false);
        }
        return ([.. Enum.GetValues<RecordField>().Where(f => first.Field(f) is not null)], first.BipedSlots is not null);
    }

    /// <summary>How many Edits the file's rules make on the modlist as the project's own rules.</summary>
    public int EditsOf(Import.RuleFile file) => _intake.EditsOf(file);

    /// <summary>The rules touching the record: the project's own, then those runtime frameworks match.</summary>
    /// <remarks>A change a later rule's change to the same part overrides names that rule; frameworks apply after the project's own.</remarks>
    public IReadOnlyList<RecordRule> Rules(IRecordContext record)
    {
        var state = _history.State;
        return RuleOverrides.Mark<RecordRule>(
            [
                .. state.Replay.AllOn[record.FormKey].Select(e => e.Origin.Own()).OfType<ProjectOrigin>().Select(o => o.Rule).Distinct()
                    .Select(r => new RecordRule(null, null, null, [.. r.Changes.Select(c => new MatchedChange(c))], Own: r)),
                .. state.Frameworks.InstalledMatches(record, state.Replay.EditsOn),
            ],
            r => r.Source, r => r.Decided, r => r.Changes, (r, changes) => r with { Changes = changes });
    }

    /// <summary>The installed copy of the project's plugin, left out of the modlist the project edits; null for none.</summary>
    public InstalledOutput? Installed { get; }

    /// <summary>The exported mod's folder, which files are built into; null until there is one.</summary>
    public string? BuiltFolder { get; set; }

    /// <summary>Makes a mod the one files are built into, the files of layers switched off since put aside and those of layers switched on put back.</summary>
    /// <param name="mod">The mod's folder.</param>
    public BuiltMod BuildInto(string mod)
    {
        var built = new BuiltMod(mod);
        built.Repair();
        DisabledBuilds.Settle(built, Project);
        BuiltFolder = mod;
        return built;
    }

    /// <summary>Puts the built files of layers switched on again back in the mod.</summary>
    public void BringBackBuilt()
    {
        if (BuiltFolder is { } folder)
        {
            DisabledBuilds.BringBack(new BuiltMod(folder), Project);
        }
    }

    /// <summary>How many files each layer has built, switched off or not, and their size in bytes, by layer ID.</summary>
    public IReadOnlyDictionary<string, (int Files, long Size)> BuiltSizes() =>
        BuiltFolder is { } folder ? DisabledBuilds.Sizes(new BuiltMod(folder)) : new Dictionary<string, (int, long)>();

    /// <summary>Deletes the files built for a layer, which then counts as not built.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <returns>As <see cref="DisabledBuilds.Clear"/>.</returns>
    public IReadOnlyList<Problem> ClearBuilt(string layer) => BuiltFolder is { } folder ? DisabledBuilds.Clear(new BuiltMod(folder), layer) : [];

    /// <summary>The files besides records a layer gives: those it holds, or those built for it, as they are in <see cref="BuiltFolder"/>.</summary>
    public LayerFiles FilesOf(RulesLayer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        return !layer.Builds ? layer.Files
            : BuiltFolder is { } folder ? _built.Of(folder, layer)
            : LayerFiles.None;
    }

    /// <summary>Gives the layers another target as one undo step, what it cannot express moved into a layer of a target that can.</summary>
    /// <param name="layers">The layers' IDs.</param>
    /// <param name="target">The new target's writer ID.</param>
    public ReplayResult Retype(IReadOnlyCollection<string> layers, string target) => _history.Retype(layers, target);

    /// <summary>What is wrong with the enabled layers, each with its layer's ID: what they stand in for that is still active, frameworks that
    /// failed to write them, files written unreported, cells left unbuilt, and Edits their writers cannot express, which the export leaves out.</summary>
    public IReadOnlyList<(string Layer, Problem Problem)> LayerProblems => _history.LayerProblems(_history.State);

    /// <summary>Takes back the places in its plugins of forms the project no longer has, in any layer, so new forms may take them.</summary>
    public void ReclaimRetiredIds() => _history.Keep(project =>
    {
        var (records, keywords) = InUse();
        return project with { Ids = project.Ids.Reclaimed(records, keywords) };
    });

    /// <summary>Raised once what no undo step takes back changes: where the project's own forms stand in its plugins, or how it was last exported.</summary>
    public event EventHandler? Kept
    {
        add => _history.Kept += value;
        remove => _history.Kept -= value;
    }

    /// <summary>Keeps how the project was just exported, for the next export to start from; not a step undo takes back.</summary>
    public void KeepExport(ExportSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _history.Keep(project => project with { LastExport = settings });
    }

    /// <summary>Keeps the places a written export gave the project's own forms, each with its editor ID, for every later export; not a step undo takes
    /// back.</summary>
    /// <param name="placed">As <see cref="ExportResult.Placed"/> gives them.</param>
    public void Keep(IdRegistry placed)
    {
        ArgumentNullException.ThrowIfNull(placed);
        _history.Keep(project =>
        {
            var named = project.Layers.SelectMany(l => l.Created).Where(c => c.EditorId.Length > 0 && placed.Records.ContainsKey(c.Record.ID))
                .DistinctBy(c => c.Record.ID).ToDictionary(c => c.Record.ID, c => c.EditorId);
            return project with { Ids = project.Ids.With(placed with { EditorIds = named }) };
        });
    }

    /// <summary>How many places in its plugins are kept for forms the project no longer has.</summary>
    public int RetiredIds
    {
        get
        {
            var (records, keywords) = InUse();
            var ids = _history.State.Project.Ids;
            var kept = ids.Reclaimed(records, keywords);
            return ids.Records.Count + ids.Keywords.Count - kept.Records.Count - kept.Keywords.Count;
        }
    }

    /// <summary>What retyping the layers would move out of them into a layer of a target that can hold it.</summary>
    /// <returns>How many rules and created records would move, and that layer's target; nothing when the new target holds it all.</returns>
    public (int Rules, int Records, string? Into) RetypeMoves(IReadOnlyCollection<string> layers, string target) => _history.RetypeMoves(layers, target);

    // the local IDs of the records any layer creates, and the editor IDs of the keywords any layer gives by name
    private (IReadOnlySet<uint> Records, IReadOnlySet<string> Keywords) InUse()
    {
        var state = _history.State;
        static string? Named(Change change) => change switch
        {
            AddKeyword { Keyword: RuntimeKeyword named } => named.EditorId,
            RemoveKeyword { Keyword: RuntimeKeyword named } => named.EditorId,
            _ => null,
        };
        var keywords = state.Project.Layers.SelectMany(l => l.Rules).SelectMany(r => r.Changes).Concat(state.Replay.All.Select(e => e.Edit.Change))
            .Select(Named).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        return (state.Project.Layers.SelectMany(l => l.Created).Select(c => c.Record.ID).ToHashSet(), keywords);
    }

    /// <summary>The order the game applies the project's sections in.</summary>
    public LayerOrder LayerOrder => _history.State.Frameworks.Order;

    /// <summary>A layer stack by section, in the order the game applies them.</summary>
    /// <param name="project">The project as the caller reads it, since a change on another thread may replace <see cref="Project"/>.</param>
    public IReadOnlyList<LayerSection> LayerSections(Project project) => Patching.LayerSections.Of(project, Patchers, Writers, path => Records.Data.TryGet(path, out _));

    /// <summary>The installed files the section's framework reads before the project's own and those it reads after; none for one no framework reads.</summary>
    public (IReadOnlyList<Import.RuleFile> Below, IReadOnlyList<Import.RuleFile> Above) InstalledAround(LayerSection section) =>
        section.Patcher is { } patcher ? Patching.LayerSections.Around(RuleFiles(patcher), _history.State.Frameworks.Layers.FilesOf(section.Target)) : ([], []);

    /// <summary>What is wrong with where the project's output is installed: plugins loading after its plugin.</summary>
    public IReadOnlyList<Problem> OutputProblems => Installed is { After.Count: > 0 } installed ? [new PluginsAfterProject(installed.Plugins[0], installed.After)] : [];

    /// <summary>The project's Edits to placed references that precombined meshes may hide in game; null for none.</summary>
    public PrecombinedEdits? PrecombinedEdits => PrecombinedEdits.Of(this);

    /// <summary>The project's Edits as the current actions produce them.</summary>
    public ReplayResult Replay => _history.State.Replay;

    /// <summary>The project's Edits, with those of the active layer a step into it can change, from one state.</summary>
    public HandEdits Hand => Now.Hand;

    /// <summary>The project, its Edits and what frameworks make of them as they stand, for reading several of them from one state.</summary>
    public SessionSnapshot Now => new(_history.State, _export.WritersIn);

    /// <summary>Counts each change to <see cref="Replay"/> and to what the frameworks make of it, for what is worked out from the project's Edits to
    /// know it is out of date.</summary>
    public long EditVersion => _history.State.EditVersion;

    /// <summary>Whether the frameworks still read the framework layers as an earlier change left them, their rebuild running.</summary>
    public bool FrameworksPending => _history.State.FrameworksPending;

    /// <summary>Raised on a worker thread once the frameworks read the framework layers as the latest change left them.</summary>
    public event EventHandler? Rebuilt
    {
        add => _history.Rebuilt += value;
        remove => _history.Rebuilt -= value;
    }

    /// <summary>Completes once the frameworks read the framework layers as the latest change left them.</summary>
    public Task Settled() => _history.Settled();

    /// <summary>The records the project creates, as its actions last made them.</summary>
    public IReadOnlySet<FormKey> Created => _records.Created;

    /// <summary>The project as it stands, as it is saved.</summary>
    public Project Project => _history.State.Project;

    /// <summary>The actions <see cref="Replay"/> replays: the enabled layers' in game order.</summary>
    public IReadOnlyList<ProjectAction> Actions => _history.State.Actions;

    /// <summary>Whether the project as it stands is the project given, as <see cref="Projects.Project.SameAs"/> tells.</summary>
    public bool SameAs(Project other) => Project.SameAs(other);

    public bool CanUndo => _history.State.CanUndo;

    public bool CanRedo => _history.State.CanRedo;

    /// <summary>Records actions as one undo step, the Traits panel's gestures as the rules they come to.</summary>
    /// <param name="step">The actions, gestures among them.</param>
    /// <param name="progress">Told how far the change has got.</param>
    public ReplayResult Do(IReadOnlyList<ProjectAction> step, IProgress<ChangeProgress>? progress = null) => _history.Do(step, progress);

    /// <summary>Called by each change once its state is worked out, before it is published; for tests to hold a change there.</summary>
    internal Action? Publishing
    {
        get => _history.Publishing;
        set => _history.Publishing = value;
    }

    /// <summary>Called by each rebuild of the frameworks once they read the layers, before it publishes; for tests to hold one there.</summary>
    internal Action? Rebuilding
    {
        get => _history.Rebuilding;
        set => _history.Rebuilding = value;
    }

    /// <summary>Makes the project what the change leaves, as one undo step: a layer operation of <see cref="LayerOperations"/>, say.</summary>
    public ReplayResult Edit(Func<Project, Project> change, IProgress<ChangeProgress>? progress = null) => _history.Edit(change, progress);

    /// <inheritdoc cref="SessionHistory.AddLayer"/>
    public ReplayResult AddLayer(Func<string, RulesLayer> make, IProgress<ChangeProgress>? progress = null) => _history.AddLayer(make, progress);

    /// <inheritdoc cref="SessionHistory.Activate"/>
    public ReplayResult Activate(string layer, IProgress<ChangeProgress>? progress = null) => _history.Activate(layer, progress);

    /// <summary>The ID of the layer edits go into; null when the project has no layers.</summary>
    public string? ActiveLayer => _history.State.ActiveLayer;

    /// <summary>The layer edits go into.</summary>
    public RulesLayer? Active => _history.State.Active;

    /// <summary>Puts what a run or an import gave into a new generated layer, as <see cref="SessionHistory.Generate"/> does.</summary>
    /// <param name="id">The new layer's ID.</param>
    /// <param name="step">What goes in, and into a layer of which name and target.</param>
    /// <param name="progress">Told how far the change is.</param>
    public ReplayResult Generate(string id, GeneratedStep step, IProgress<ChangeProgress>? progress = null) =>
        _history.Generate([(id, step)], progress);

    /// <summary>Puts what runs gave into new generated layers as one undo step, as <see cref="SessionHistory.Generate"/> does.</summary>
    public ReplayResult Generate(IReadOnlyList<(string Id, GeneratedStep Step)> steps, IProgress<ChangeProgress>? progress = null) => _history.Generate(steps, progress);

    /// <summary>What the always-on Recipes suggest for the records and the user has neither accepted nor dismissed, as <see cref="SuggestionStates.Shared"/>
    /// keeps them, read as a new run reads them: through the active layer.</summary>
    public IReadOnlyList<SuggestionState> Suggest(IReadOnlyList<IRecordContext> records, CancellationToken cancel = default)
    {
        var state = _history.State;
        var view = ViewOf(state, Counting(state, null));
        var replay = view.Below.Of(records.Select(r => r.FormKey));
        // runtime layers evaluate each record on its own, so large selections spread across cores
        IReadOnlyList<IRecordContext> effective = [.. records.AsParallel().AsOrdered().WithCancellation(cancel).Select(view.Of)];
        return SuggestionStates.Shared(
            SuggestionStates.For(state.Frameworks.Patchers, replay, effective, view, SuggestionAsk.Shown(state.Frameworks.Patchers) with { Dismissed = state.Project.Dismissals }, cancel), replay, effective);
    }

    /// <summary>Renames the project; not a step undo takes back.</summary>
    public ReplayResult Rename(string name) => _history.Rename(name);

    public ReplayResult Undo(IProgress<ChangeProgress>? progress = null) => _history.Undo(progress);

    public ReplayResult Redo(IProgress<ChangeProgress>? progress = null) => _history.Redo(progress);

    /// <inheritdoc cref="SessionHistory.LatestStep"/>
    public object? LatestStep => _history.LatestStep;

    /// <inheritdoc cref="SessionHistory.Join"/>
    public void Join(object? since) => _history.Join(since);

    /// <inheritdoc cref="SessionHistory.UndoStep"/>
    public bool UndoStep(object step, IProgress<ChangeProgress>? progress = null) => _history.UndoStep(step, progress);

    /// <summary>Every record of a type: the load order's, then those the project creates, named as the project names them.</summary>
    /// <remarks>For <see cref="RecordKind.IsAll"/>, every type's records at once, each keeping its type.</remarks>
    public RecordCatalog Catalog(RecordKind kind)
    {
        if (!kind.IsAll)
        {
            return _records.Catalog(kind);
        }
        Records.ReadCatalogs(Records.Kinds);
        return _all = RecordCatalog.Of(kind, Records.Kinds.Select(_records.Catalog));
    }

    /// <summary>The placed references of base objects; the first call reads every active plugin's references.</summary>
    public async Task<IReadOnlyList<IndexedReference>> ReferencesOf(IReadOnlyCollection<FormKey> bases)
    {
        var index = await Records.ReferencesAsync().ConfigureAwait(false);
        return [.. bases.SelectMany(index.Of)];
    }

    /// <summary>Contexts for records of one type, as Traits see them.</summary>
    /// <remarks>For <see cref="RecordKind.IsAll"/>, each record as the type the catalog of every type read it as.</remarks>
    public IReadOnlyList<IRecordContext> Contexts(RecordKind kind, IEnumerable<RecordSummary> records)
    {
        if (!kind.IsAll)
        {
            return _records.Contexts(kind, records);
        }
        var all = _all ?? Catalog(kind);
        List<RecordSummary> wanted = [.. records];
        List<IGrouping<RecordKind, RecordSummary>> byKind = [.. wanted.GroupBy(all.KindOf)];
        Records.Read(byKind.Select(g => (g.Key, g.Where(r => r.Plugin != ProjectRecords.Plugin))));
        var found = byKind.SelectMany(g => _records.Contexts(g.Key, g)).ToDictionary(c => c.FormKey);
        return [.. wanted.Select(r => found.GetValueOrDefault(r.FormKey)).OfType<IRecordContext>()];
    }

    /// <summary>Every record of each listed type any of the run types suggests for, as <see cref="Catalog"/> has them, one catalog per type.</summary>
    public IReadOnlyList<RecordCatalog> CatalogsFor(IEnumerable<RecipeRunType> types)
    {
        List<RecipeRunType> wanted = [.. types];
        List<RecordKind> kinds = [.. Records.Kinds.Where(k => wanted.Any(t => t.AppliesTo(k.Name)))];
        Records.ReadCatalogs(kinds);
        return [.. kinds.Select(_records.Catalog)];
    }

    /// <summary>Contexts for every record of each listed type the run type suggests for, as <see cref="CatalogsFor"/> finds them.</summary>
    /// <param name="type">The run type.</param>
    public IReadOnlyList<IRecordContext> EveryRecord(RecipeRunType type)
    {
        List<(RecordKind Kind, IReadOnlyList<RecordSummary> Records)> byKind = [.. CatalogsFor([type]).Select(c => (c.Kind, c.Records))];
        Records.Read(byKind.Select(k => (k.Kind, k.Records.Where(r => r.Plugin != ProjectRecords.Plugin))));
        return [.. byKind.SelectMany(k => _records.Contexts(k.Kind, k.Records))];
    }

    /// <summary>The records as <see cref="Baseline"/> and then the project's Edits leave what a record list shows of them: name, and slots for a
    /// type with them.</summary>
    /// <returns>Only records whose name or slots something could change: for a type without slots, those with an Edit or of a type a runtime framework
    /// can rename, each by its own type where the list shows every type.</returns>
    public IReadOnlyList<IRecordContext> Listed(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var state = _history.State;
        var layers = state.Frameworks.ListedLayers(kind.Slotted);
        var all = kind.IsAll ? _all ?? Catalog(kind) : null;
        Dictionary<RecordKind, bool> changing = [];
        bool Changed(RecordKind own) => changing.TryGetValue(own, out var known) ? known : changing[own] = state.Frameworks.ListedChange(own, kind.Slotted);
        List<RecordSummary> wanted = [.. records.Where(r => kind.Slotted || state.Replay.AllOn.Contains(r.FormKey) || (layers > 0 && Changed(all?.KindOf(r) ?? kind)))];
        return wanted.Count == 0 ? [] : [.. Contexts(kind, wanted).AsParallel().AsOrdered().Select(r => state.Frameworks.Runtime.Effective(r, layers, state.Replay.EditsOn))];
    }

    /// <summary>The records whose name or slots <see cref="Listed"/> gives may differ after a change.</summary>
    /// <param name="kind">The records' type.</param>
    /// <param name="replay">What the change replayed to.</param>
    /// <returns>Those the change touched; null when any may differ.</returns>
    public IReadOnlySet<FormKey>? Relisted(RecordKind kind, ReplayResult replay) => Relisted(kind, replay.Changed);

    /// <summary>The records whose name or slots <see cref="Listed"/> gives may differ once changes touched some records.</summary>
    /// <param name="kind">The records' type.</param>
    /// <param name="touched">The records the changes touched; null for any.</param>
    /// <returns>Those touched; null when any may differ.</returns>
    public IReadOnlySet<FormKey>? Relisted(RecordKind kind, IReadOnlySet<FormKey>? touched) =>
        touched is { } changed && !_history.State.Frameworks.ListedLayersRead(kind.IsAll ? null : kind.Name, kind.Slotted, type => changed.Any(k => Modlist.IsRecordType(k, type) != false)) ? changed : null;

    /// <summary>Whether what the runtime frameworks give records of the type may differ for records changes did not touch: a framework reads records of
    /// a type they touched.</summary>
    /// <param name="kind">The records' type.</param>
    /// <param name="touched">The records the changes touched; null for any.</param>
    public bool FrameworksRead(RecordKind kind, IReadOnlySet<FormKey>? touched) =>
        touched is not { } changed || _history.State.Frameworks.LayersRead(kind.IsAll ? null : kind.Name, type => changed.Any(k => Modlist.IsRecordType(k, type) != false));

    /// <summary>The record after the plugins: with each of the project's layers that edits it in turn, named as the project names it, then with each
    /// runtime framework that changes it.</summary>
    /// <param name="record">The record, read earlier through <see cref="Contexts"/> or resolution.</param>
    /// <param name="editsName">The name of Edits no layer of the project's holds.</param>
    /// <param name="offered">Names a derived layer the project lacks, to add what each would make of the record last; none is added when null.</param>
    public RecordLayers Layers(FormKey record, string editsName, Func<DerivedLayer, string>? offered = null)
    {
        var keywords = new PreviewKeywords(Modlist);
        var layers = new List<(string, IMajorRecordGetter)>();
        var decided = new Dictionary<int, IMajorRecordGetter>();
        var added = 0;
        if (_records.Known(record) is { } context)
        {
            var state = _history.State;
            List<Edit> applied = [];
            void Add(string name, IReadOnlyList<Edit> edits)
            {
                if (edits.Any(e => Patching.OverriddenEdits.BuildsOn(e.Change)))
                {
                    decided[layers.Count] = EditPreview.Of(context, [.. applied, .. edits.Where(e => !Patching.OverriddenEdits.BuildsOn(e.Change))], Modlist, keywords, _export.Carrier);
                }
                applied.AddRange(edits);
                layers.Add((name, EditPreview.Of(context, [.. applied], Modlist, keywords, _export.Carrier)));
            }
            // the project's plugin Edits layer by layer, then each framework in the order the chain runs them, as the game applies them
            var names = state.Project.Layers.ToDictionary(l => l.Id, l => l.Name, StringComparer.Ordinal);
            foreach (var layer in state.Replay.EditsOn[record].GroupBy(e => e.Origin.Own()?.Layer))
            {
                Add(layer.Key is { } id && names.TryGetValue(id, out var name) ? name : editsName, [.. layer.Select(e => e.Edit)]);
            }
            var planned = layers.Count > 0 ? layers[^1].Item2 : context.Record;
            var effects = RuntimeEffects(state, context).ToList();
            foreach (var stage in effects.GroupBy(e => e.Origin switch { RuntimeOrigin runtime => runtime.Framework, LayerOrigin layer => layer.Runtime.Framework, _ => "" }))
            {
                Add(stage.Key, [.. stage.Select(e => e.Edit)]);
            }
            if (offered is not null && Catalog(Records.Kind(context.RecordType)).Find(record) is { } summary)
            {
                var had = state.Project.Enabled(LayerOrder).Select(l => (l.Settings as DerivedSettings)?.Kind).ToHashSet();
                foreach (var (kind, write) in DerivedPreview.Of(Records.Data, summary).Where(d => !had.Contains(d.Layer)))
                {
                    // a new layer is the project's last, and frameworks change what it leaves
                    var made = (IMajorRecord)RecordCopy.WithoutChildren(planned);
                    write(made);
                    layers.Add((offered(kind), EditPreview.Of(new RecordContext(made, context.RecordType, context.Plugin, Modlist.FindKeyword), [.. effects.Select(e => e.Edit)], Modlist, keywords)));
                    added++;
                }
            }
        }
        return new RecordLayers(layers, form => Modlist.KeywordEditorId(form) ?? keywords.EditorId(form), decided) { Offered = added };
    }

    /// <summary>How mods show the record once runtime frameworks and the project's Edits apply; previews that show nothing are left out.</summary>
    /// <param name="record">The record, read earlier through <see cref="Contexts"/> or resolution.</param>
    public IReadOnlyList<ShownPreview> Previews(FormKey record)
    {
        if (_records.Known(record) is not { } context)
        {
            return [];
        }
        var state = _history.State;
        List<Edit> edits = [.. Applied(state, context).Select(e => e.Edit)];
        var shown = new List<ShownPreview>();
        foreach (var preview in state.Frameworks.Patchers.Previews)
        {
            // each preview its own, as one could apply changes to what it is handed
            var shows = Untrusted.Run(() => preview.Show(EffectiveContext.Of(context, edits, Modlist)));
            if (!shows.TryGet(out var rows, out var error) || rows.Count > 0)
            {
                shown.Add(new ShownPreview(preview.Info.Name, preview.Info.Description, rows ?? [], error));
            }
        }
        return shown;
    }

    /// <summary>An NPC's entries and outfits once runtime frameworks and then the project's Edits apply; null for a record that is not an NPC.</summary>
    /// <param name="record">The record, read earlier through <see cref="Contexts"/> or resolution.</param>
    public NpcEntries? Entries(IRecordContext record) => NpcEntries.Of(record, Applied(_history.State, record));

    /// <summary>The record once runtime frameworks and then the project's Edits apply, with its keywords and what put each there.</summary>
    /// <param name="record">The record, read earlier through <see cref="Contexts"/> or resolution.</param>
    /// <returns>Null for a record the session has not read.</returns>
    public RecordOverview? Overview(FormKey record)
    {
        if (_records.Known(record) is not { } context)
        {
            return null;
        }
        var state = _history.State;
        return new RecordOverview(EffectiveOf(state, context), KeywordSources.Of(context, Applied(state, context), Modlist));
    }

    public ExportPlan Plan() => _export.Plan();

    /// <summary>How many files an export takes from the enabled layers holding some.</summary>
    public int HeldFiles()
    {
        var state = _history.State;
        return state.Project.Enabled(state.Frameworks.Order).SelectMany(l => FilesOf(l).List.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Count();
    }

    /// <summary>Writes each target in use to a file under its output name; the places it gives forms are kept only through <see cref="Keep"/>.</summary>
    /// <param name="format">How the Plugin target is written.</param>
    /// <param name="output">Where the files go.</param>
    /// <param name="layout">How the Plugin target lays its records out; null for one full plugin.</param>
    public ExportResult Export(ExportFormat format, OutputFiles output, PluginLayout? layout = null) => _export.Export(format, output, layout);

    /// <summary>What a plugin export would need of its plugins; null when the Plugin target writes nothing.</summary>
    public PluginShape? PluginShape() => _export.PluginShape();

    internal static IReadOnlyList<AppliedEdit> RuntimeEffects(SessionState state, IRecordContext record) =>
        state.Frameworks.Runtime.Effects(record, state.Frameworks.Runtime.Layers.Count, state.Replay.EditsOn);

    /// <summary>The Traits that apply to any of the records, as <see cref="Patching.TraitStates.For(PatcherSessions, ReplayResult, IReadOnlyList{IRecordContext}, IModlistContext, Func{IRecordContext, IEnumerable{AppliedEdit}}, Func{string, string?}?, CancellationToken)"/>
    /// gives them for the project as it stands.</summary>
    public IReadOnlyList<TraitState> TraitStates(IReadOnlyList<IRecordContext> records, CancellationToken cancel = default) => TraitStates(Now, records, cancel);

    /// <summary>The Traits that apply to any of the records, for the project as the snapshot has it.</summary>
    public IReadOnlyList<TraitState> TraitStates(SessionSnapshot now, IReadOnlyList<IRecordContext> records, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(now);
        var state = now.State;
        return Patching.TraitStates.For(state.Frameworks.Patchers, state.Replay, records, Effective(state, records, cancel), r => RuntimeEffects(state, r), Modlist.ModOf, cancel);
    }

    /// <summary>The records as runtime frameworks and then the project's Edits leave them, each the same object while neither changes; callers only
    /// read them.</summary>
    public IReadOnlyList<IRecordContext> Effective(IReadOnlyList<IRecordContext> records, CancellationToken cancel = default) => Effective(_history.State, records, cancel);

    // runtime layers evaluate each record on its own, so large selections spread across cores
    private static IReadOnlyList<IRecordContext> Effective(SessionState state, IReadOnlyList<IRecordContext> records, CancellationToken cancel) =>
        [.. records.AsParallel().AsOrdered().WithCancellation(cancel).Select(r => EffectiveOf(state, r))];

    private static IRecordContext EffectiveOf(SessionState state, IRecordContext record) =>
        state.Frameworks.Runtime.Effective(record, state.Frameworks.Runtime.Layers.Count, state.Replay.EditsOn);

    // what the game does to the record, whether or not the panels show the baseline
    private static List<AppliedEdit> Applied(SessionState state, IRecordContext record) => [.. state.Replay.EditsOn[record.FormKey], .. RuntimeEffects(state, record)];

    private ReferencePlacement? Placement(FormKey reference) =>
        Records.ReferencesAsync().Result is var index && index.Find(reference) is { } found ? new ReferencePlacement(found.Cell, index.WorldspaceOf(found.Cell)) : null;

    private IRecordContext? LoadOrderRecord(FormKey form, string recordType) => Records.FindKind(recordType) is { } kind ? _records.LoadOrder(form, kind) : null;
}
