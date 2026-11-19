// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Coverage;
using PatchStudio.Core.Export;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>An open project over its modlist: actions with undo, the Edits they replay to, and export.</summary>
/// <remarks>Members are safe to call from any thread.</remarks>
public sealed class ProjectSession
{
    // where distribution and form-list targets usually are
    private static readonly string[] LikelyTargets = ["LeveledItem", "Container", "Outfit", "Npc", "FormList"];

    // the default format for a kind of Edit several can write
    private static readonly string[] PreferredConfigWriters = ["kid", "spid", "flm", "robco", "skypatcher", "okt"];

    private readonly Lock _lock = new();
    private readonly Guid _modlistId;
    private readonly ActionHistory _history;
    private readonly Dictionary<EditType, string> _formats;
    private readonly Dictionary<string, uint> _keywordIds;
    private readonly Dictionary<FormKey, IRecordContext?> _contexts = [];
    // where the project file says its records were last found
    private readonly IReadOnlyDictionary<FormKey, string> _storedTypes;
    private readonly IReadOnlyList<IPatcher> _patchers;
    private readonly IReadOnlySet<string>? _quiet;
    private readonly IProgress<RuntimeWork?>? _working;
    // null when the session has no coverage
    private readonly Lazy<SessionCoverage>? _coverage;
    private RuntimeChain _runtime;

    // the rule files the project's actions took in, which the runtime chain runs without
    private HashSet<string> _ignored = [];
    private ILookup<FormKey, Edit> _editsOn = null!;

    // the records the actions create, rebuilt when those actions change
    private IReadOnlyList<CreateRecord> _creates = [];
    private IReadOnlyDictionary<FormKey, ResolvedRecord> _created = new Dictionary<FormKey, ResolvedRecord>();
    private List<Problem> _createProblems = [];

    /// <summary>Loads the modlist's data and opens the project on it.</summary>
    /// <param name="source">The modlist's data folder.</param>
    /// <param name="project">The project as saved.</param>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="progress">Told each step as it starts.</param>
    /// <param name="options">Whether there is coverage and which patchers suggest; <see cref="SessionOptions.Default"/> when null.</param>
    /// <param name="working">Told the work runtime layers do over many records, then null once done.</param>
    public static ProjectSession Open(
        DataSource source, Project project, IEnumerable<IPatcher> patchers, IProgress<OpenStage>? progress = null, SessionOptions? options = null,
        IProgress<RuntimeWork?>? working = null)
    {
        // Mutagen's first mod of a game takes a second to set up, which needs nothing from the data
        _ = Task.Run(() => RecordKinds.For(source.Release));
        var stages = new OpenStageLog(progress, Log.For("Opening"));
        var session = new ProjectSession(GameData.Load(source, stages), project, patchers, stages, options, working);
        stages.Done();
        return session;
    }

    /// <param name="data">The modlist's data.</param>
    /// <param name="project">The project as saved.</param>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="progress">Told each step as it starts.</param>
    /// <param name="options">Whether there is coverage and which patchers suggest; <see cref="SessionOptions.Default"/> when null.</param>
    /// <param name="working">Told the work runtime layers do over many records, then null once done.</param>
    public ProjectSession(
        GameData data, Project project, IEnumerable<IPatcher> patchers, IProgress<OpenStage>? progress = null, SessionOptions? options = null,
        IProgress<RuntimeWork?>? working = null)
    {
        options ??= SessionOptions.Default;
        progress?.Report(OpenStage.ReadingRecordTypes);
        _modlistId = project.ModlistId;
        // kept for the modlist the project patches, which a project without one has not
        var caches = options.Caches is { } root && project.ModlistId != Guid.Empty ? Path.Combine(root, project.ModlistId.ToString("N")) : null;
        Records = new RecordResolver(data, RecordKinds.For(data.Source.Release), caches is null ? null : Path.Combine(caches, "references.bin"));
        var usage = new KeywordUsage(Records);
        RecordKind[] carriers = [.. Records.Kinds.Where(k => k.Name is "ObjectEffect" or "Spell" or "MagicEffect")];
        var effects = new EffectKeywords(key => Records.ResolveAmong([key], carriers).GetValueOrDefault(key)?.Record);
        var editorIds = new EditorIdIndex(data, Records.Kinds);
        _coverage = options.Coverage ? new(() => new SessionCoverage(this, values: caches is null ? null : Path.Combine(caches, "coverage.bin"))) : null;
        Modlist = new ModlistContext(
            data, Records.Catalog(Records.Kind("Keyword")), _coverage is { } coverage ? () => coverage.Value : null, usage.On, effects, Records.IsRecordType, editorIds.Find,
            LoadOrderRecord, Records.LinkValues, Placement, Records.FormsOf, options.OffersMissing);
        // read ahead, off the session's thread
        _ = Task.Run(() =>
        {
            usage.On("Armor");
            usage.On("Weapon");
        });
        var races = Records.Kind("Race");
        Skeletons = new Skeletons(Modlist.OpenFile, data.Source.Release, () => Records.Records(races, Records.Catalog(races).Records).Values.SelectMany(ModelFiles.SkeletonsOf));
        _patchers = [.. patchers];
        progress?.Report(OpenStage.OpeningPatchers);
        (_quiet, _working) = (options.QuietPatchers, working);
        // the frameworks' files are read at open, so one that cannot be read fails its patcher, unless the editor reads plugins only
        Patchers = PatcherSessions.Open(_patchers, Modlist, options.QuietPatchers);
        PluginsOnly = project.PluginsOnly;
        if (!PluginsOnly)
        {
            Patchers = Patchers.WithLayersRead();
        }
        _runtime = Chain();
        LogPatchers();
        var addons = Records.Kind("ArmorAddon");
        var plugin = new EspWriter(data.Source.Release, data.LoadOrder, data.Language, keys => Records.Resolve(keys, [addons]), new Modlists.Reading.PluginReader(data).Open, KeywordId);
        BuiltInWriters = [plugin, new SpriggitWriter(plugin, data.Source.Release, SpriggitCli.Find)];
        _history = new ActionHistory(project.Actions);
        _formats = [with(project.Formats)];
        _keywordIds = new Dictionary<string, uint>(project.KeywordIds, StringComparer.OrdinalIgnoreCase);
        _storedTypes = project.RecordTypes;
        progress?.Report(OpenStage.Replaying);
        Replay = Refresh();
        if (caches is not null)
        {
            // read or built in the background, so placed references are ready before they are asked for
            _ = Records.ReferencesAsync();
        }
    }

    public RecordResolver Records { get; }

    public ModlistContext Modlist { get; }

    /// <summary>Forgets what the session keeps between sessions, in memory and on disk, so none of it is written back once the cache folder is cleared.</summary>
    public void ForgetKept()
    {
        if (_coverage is { IsValueCreated: true } coverage)
        {
            coverage.Value.ClearValues();
        }
    }

    /// <summary>The data folder's skeletons, each read once.</summary>
    public Skeletons Skeletons { get; }

    public PatcherSessions Patchers { get; private set; }

    private IReadOnlyList<IWriter> BuiltInWriters { get; }

    /// <summary>The built-in plugin writer, then those the patchers contribute.</summary>
    public IReadOnlyList<IWriter> Writers => [.. BuiltInWriters, .. Patchers.Writers];

    /// <summary>
    /// Whether the editor reads only plugins, leaving every installed framework file unread, so runtime frameworks' rules are no part of the records; saved with the
    /// project. Turned off, the frameworks' files are read then, failing a patcher whose files cannot be read.
    /// </summary>
    public bool PluginsOnly
    {
        get;
        set
        {
            lock (_lock)
            {
                if (field == value)
                {
                    return;
                }
                field = value;
                if (!value)
                {
                    Patchers = Patchers.WithLayersRead();
                }
                _runtime = Chain();
                if (!value)
                {
                    LogPatchers();
                }
            }
        }
    }

    /// <summary>The patchers offering runtime layers, found without reading their files, to take rule files in from.</summary>
    public IReadOnlyList<PatcherManifest> RuleSources =>
        [.. Patchers.Sessions.Where(s => Untrusted.Run(() => s.Session.HasRuntimeLayers).TryGet(out var has, out _) && has).Select(s => s.Patcher)];

    /// <summary>What runtime frameworks' installed rules cannot be reproduced, per layer.</summary>
    public IReadOnlyList<(string Layer, IReadOnlyList<string> Problems)> BaselineProblems =>
        [.. _runtime.Layers.Select(l => (l.Info.Name, l.Problems)).Where(p => p.Problems.Count > 0)];

    /// <summary>The runtime frameworks the editor runs, by name, in the order they patch; none with <see cref="PluginsOnly"/>.</summary>
    public IReadOnlyList<string> Frameworks => [.. _runtime.Layers.Select(l => l.Info.Name)];

    /// <summary>Those of the records a runtime framework changes; none with <see cref="PluginsOnly"/>.</summary>
    /// <param name="kind">The records' type.</param>
    /// <param name="records">The records to look through.</param>
    /// <param name="framework">The framework, as <see cref="Frameworks"/> names it.</param>
    public IReadOnlySet<FormKey> ChangedBy(RecordKind kind, IReadOnlyList<RecordSummary> records, string framework)
    {
        HashSet<FormKey> changed = [.. Contexts(kind, records).Where(r => RuntimeEffects(r).Any(e => e.Origin is RuntimeOrigin { } origin && origin.Framework == framework)).Select(r => r.FormKey)];
        return changed;
    }

    /// <summary>What runtime frameworks do to the record; nothing with <see cref="PluginsOnly"/>.</summary>
    public IReadOnlyList<AppliedEdit> Baseline(IRecordContext record) => RuntimeEffects(record);

    /// <summary>Every rule the runtime frameworks have installed, in the order they patch, each with its framework, mod and line.</summary>
    public IReadOnlyList<RecordRule> InstalledRules() =>
    [
        .. _runtime.Layers.SelectMany(layer => (Untrusted.Try(() => layer.Rules.ToList()) ?? [])
            .Where(r => r.Source is not null)
            .Select(r => new RecordRule(layer.Info.Name, Modlist.ModOf(r.Source!.Path), r.Source, [.. r.Changes.Select(c => new MatchedChange(c))]))),
    ];

    /// <summary>The installed rule files the project has taken in, by path in the data folder, which its frameworks no longer read in the editor.</summary>
    public IReadOnlySet<string> TakenIn
    {
        get
        {
            lock (_lock)
            {
                return _ignored;
            }
        }
    }

    /// <summary>Every installed rule file the project has not taken in, in the order the frameworks patch; files a patcher cannot read are left out.</summary>
    /// <param name="patcher">The ID of the one patcher whose files to read; every patcher's when null.</param>
    public IReadOnlyList<Import.RuleFile> RuleFiles(string? patcher = null)
    {
        lock (_lock)
        {
            var layers = Patchers.Sessions.Where(s => patcher is null || s.Patcher.Id == patcher)
                .SelectMany(s => Untrusted.Try(() => s.Session.RuntimeLayers) ?? [])
                .OrderBy(l => l.Info.Stage, Contract.RuntimeStage.GameOrder);
            return Import.RuleImport.Files(layers, Modlist.ModOf, _ignored);
        }
    }

    /// <summary>The actions taking the files in, an added keyword that a Trait adds alone on every record its rule matches becoming that Trait.</summary>
    /// <param name="files">Files <see cref="RuleFiles"/> listed, in its order.</param>
    public IReadOnlyList<ProjectAction> ImportActions(IReadOnlyList<Import.RuleFile> files)
    {
        var promotion = new Import.TraitPromotion(Patchers);
        lock (_lock)
        {
            Resolve(files.SelectMany(f => f.Rules).SelectMany(r => Contract.Rules.RuleScope.Forms(r.Filter) ?? Enumerable.Empty<FormKey>()));
            return Import.RuleImport.Actions(files, rule => promotion.Promote(rule, Matched(rule)));
        }
    }

    // the records a rule matches as the load order leaves them
    private List<IRecordContext> Matched(Contract.Rules.Rule rule)
    {
        var match = rule.Filter.Compile(Modlist);
        bool Matches(IRecordContext r) => match(EffectiveContext.From(r, Modlist)) == true;
        if (Contract.Rules.RuleScope.Forms(rule.Filter) is { } forms)
        {
            return [.. forms.Select(f => _contexts.GetValueOrDefault(f)).OfType<IRecordContext>().Where(Matches)];
        }
        return [.. (Contract.Rules.RuleScope.RecordTypes(rule.Filter) ?? new HashSet<string>()).SelectMany(RecordsOf).Where(Matches)];
    }

    /// <summary>How many records the rule matches as the load order leaves them.</summary>
    public int Matching(Contract.Rules.Rule rule)
    {
        lock (_lock)
        {
            Resolve(Contract.Rules.RuleScope.Forms(rule.Filter) ?? Enumerable.Empty<FormKey>());
            return Matched(rule).Count;
        }
    }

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
    public int EditsOf(Import.RuleFile file)
    {
        var actions = file.Rules.Select(r => (ProjectAction)new AddRule(r)).ToList();
        lock (_lock)
        {
            Resolve(actions.SelectMany(ActionTargets.Of));
            return ProjectReplay.Replay(actions, Patchers, k => _contexts.GetValueOrDefault(k), Modlist, RecordsOf).Edits.Count;
        }
    }

    /// <summary>The rules touching the record: the project's own, then those runtime frameworks match unless <see cref="PluginsOnly"/>.</summary>
    /// <remarks>A change a later rule's change to the same part overrides names that rule; frameworks apply after the project's own.</remarks>
    public IReadOnlyList<RecordRule> Rules(IRecordContext record) => RuleOverrides.Mark<RecordRule>(
        [
            .. Replay.Edits.Where(e => e.Edit.Target == record.FormKey).Select(e => e.Origin).OfType<ProjectOrigin>().Select(o => o.Rule).Distinct()
                .Select(r => new RecordRule(null, null, null, [.. r.Changes.Select(c => new MatchedChange(c))], Own: r)),
            .. _runtime.Matches(record),
        ],
        r => r.Source, r => r.Decided, r => r.Changes, (r, changes) => r with { Changes = changes });

    // slots need the layers up to the last that can change them, since a slot change can depend on what earlier layers did
    // the runtime layers to run for what a record list shows: up to the last that can change a name, or slots where the type has them
    private int ListedLayers(bool slotted) =>
        _runtime.Layers.Select((l, i) => l.Info.Changes.Contains(typeof(SetName)) || l.Info.Changes.Contains(typeof(AddNameTag))
            || (slotted && (l.Info.Changes.Contains(typeof(AddBipedSlot)) || l.Info.Changes.Contains(typeof(RemoveBipedSlot)))) ? i + 1 : 0).DefaultIfEmpty().Max();

    /// <summary>The project's Edits as the current actions produce them.</summary>
    public ReplayResult Replay
    {
        get;
        private set
        {
            field = value;
            _editsOn = value.Edits.ToLookup(e => e.Edit.Target, e => e.Edit);
            EditVersion++;
        }
    }

    /// <summary>Counts each change to <see cref="Replay"/>, for what is worked out from the project's Edits to know it is out of date.</summary>
    public long EditVersion { get; private set; }

    public Project Project
    {
        get
        {
            lock (_lock)
            {
                return new Project(_modlistId, [.. _history.Actions])
                {
                    Formats = new Dictionary<EditType, string>(_formats),
                    KeywordIds = new Dictionary<string, uint>(_keywordIds, StringComparer.OrdinalIgnoreCase),
                    RecordTypes = RecordTypes(),
                    PluginsOnly = PluginsOnly,
                };
            }
        }
    }

    public bool CanUndo
    {
        get
        {
            lock (_lock)
            {
                return _history.CanUndo;
            }
        }
    }

    public bool CanRedo
    {
        get
        {
            lock (_lock)
            {
                return _history.CanRedo;
            }
        }
    }

    /// <summary>Records actions as one undo step, the Traits panel's gestures as the rules they come to.</summary>
    public ReplayResult Do(IReadOnlyList<ProjectAction> step) => Change(() => _history.Do(TraitGestures.Resolve(step, _history.Actions, Trial)));

    public ReplayResult Undo() => Change(_history.Undo);

    public ReplayResult Redo() => Change(_history.Redo);

    /// <summary>Every record of a type: the load order's, then those the project creates, named as the project names them.</summary>
    public RecordCatalog Catalog(RecordKind kind)
    {
        IReadOnlyList<ResolvedRecord> created;
        lock (_lock)
        {
            created = [.. _created.Values.Where(r => r.Kind == kind)];
        }
        if (created.Count == 0)
        {
            return Records.Catalog(kind);
        }
        var names = Replay.Edits.Where(e => e.Edit.Change is SetName).ToLookup(e => e.Edit.Target, e => ((SetName)e.Edit.Change).Name);
        return Records.Catalog(kind).With([.. created.Select(r => new RecordSummary(r.Record.FormKey, r.Record.EditorID, names[r.Record.FormKey].LastOrDefault(), [r.Plugin]))]);
    }

    /// <summary>The placed references of base objects; the first call reads every active plugin's references.</summary>
    public async Task<IReadOnlyList<IndexedReference>> ReferencesOf(IReadOnlyCollection<FormKey> bases)
    {
        var index = await Records.ReferencesAsync().ConfigureAwait(false);
        return [.. bases.SelectMany(index.Of)];
    }

    /// <summary>Contexts for records of one type, as Traits see them.</summary>
    public IReadOnlyList<IRecordContext> Contexts(RecordKind kind, IEnumerable<RecordSummary> records)
    {
        var summaries = records.ToList();
        var plugins = new Dictionary<FormKey, ModKey>();
        lock (_lock)
        {
            // created records keep the contexts they were made with
            foreach (var summary in summaries.Where(s => s.Plugin != ProjectRecords.Plugin && _contexts.GetValueOrDefault(s.FormKey) is null))
            {
                plugins.TryAdd(summary.FormKey, summary.Plugin);
            }
        }
        var found = Records.Records(kind, summaries.Where(s => plugins.ContainsKey(s.FormKey)).DistinctBy(s => s.FormKey));
        lock (_lock)
        {
            foreach (var (key, record) in found)
            {
                _contexts[key] = Modlist.ContextOf(record, kind, plugins[key]);
            }
            return [.. summaries.Select(s => _contexts.GetValueOrDefault(s.FormKey)).OfType<IRecordContext>()];
        }
    }

    /// <summary>The records as <see cref="Baseline"/> and then the project's Edits leave what a record list shows of them: name, and slots for a
    /// type with them.</summary>
    /// <returns>Only records whose name or slots something could change; for a type without slots, those an Edit or a runtime framework renames.</returns>
    public IReadOnlyList<IRecordContext> Listed(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var layers = ListedLayers(kind.Slotted);
        var edited = Replay.Edits.Select(e => e.Edit.Target).ToHashSet();
        List<RecordSummary> wanted = [.. records.Where(r => kind.Slotted || layers > 0 || edited.Contains(r.FormKey))];
        return wanted.Count == 0 ? [] : TraitStates.Effective(Replay, Contexts(kind, wanted), Modlist, r => RuntimeEffects(r, layers));
    }

    /// <summary>The record after the plugins: with each runtime framework that changes it in turn, then with the project's Edits.</summary>
    /// <param name="record">The record, read earlier through <see cref="Contexts"/> or resolution.</param>
    /// <param name="editsName">The name of the Edits layer.</param>
    /// <returns>Each framework's layer named for it; a layer only where something changes.</returns>
    public IReadOnlyList<(string Name, IMajorRecordGetter Record)> Layers(FormKey record, string editsName)
    {
        if (Known(record) is not { } context)
        {
            return [];
        }
        var applied = new List<Edit>();
        var layers = new List<(string, IMajorRecordGetter)>();
        // the chain runs frameworks in order, so grouping keeps it
        foreach (var stage in Baseline(context).GroupBy(e => e.Origin is RuntimeOrigin runtime ? runtime.Framework : ""))
        {
            applied.AddRange(stage.Select(e => e.Edit));
            layers.Add((stage.Key, EditPreview.Of(context, [.. applied], Modlist)));
        }
        var edits = Replay.Edits.Where(e => e.Edit.Target == record).Select(e => e.Edit).ToList();
        if (edits.Count > 0)
        {
            layers.Add((editsName, EditPreview.Of(context, [.. applied, .. edits], Modlist)));
        }
        return layers;
    }

    /// <summary>How mods show the record once runtime frameworks and the project's Edits apply; previews that show nothing are left out.</summary>
    /// <param name="record">The record, read earlier through <see cref="Contexts"/> or resolution.</param>
    public IReadOnlyList<ShownPreview> Previews(FormKey record)
    {
        if (Known(record) is not { } context)
        {
            return [];
        }
        // what the game shows, whether or not the panels show the baseline
        List<Edit> edits = [.. RuntimeEffects(context).Select(e => e.Edit), .. Replay.Edits.Where(e => e.Edit.Target == record).Select(e => e.Edit)];
        var shown = new List<ShownPreview>();
        foreach (var preview in Patchers.Previews)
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

    /// <summary>The writers an export in the format writes with, most preferred first.</summary>
    public IReadOnlyList<IWriter> WritersFor(ExportFormat format) => format switch
    {
        ExportFormat.Plugin => [Writers.First(w => w.Info.Id == EspWriter.Id)],
        ExportFormat.Spriggit => [Writers.First(w => w.Info.Id == SpriggitWriter.Id)],
        ExportFormat.PatcherConfig => [.. Patchers.Writers.OrderBy(w => Array.IndexOf(PreferredConfigWriters, w.Info.Id) is var i and >= 0 ? i : int.MaxValue)],
        _ => throw new System.Diagnostics.UnreachableException(),
    };

    /// <summary>The writer ID chosen for each kind of Edit a patcher config export writes.</summary>
    public IReadOnlyDictionary<EditType, string> Formats
    {
        get
        {
            lock (_lock)
            {
                return new Dictionary<EditType, string>(_formats);
            }
        }
    }

    // a keyword no plugin defines keeps the ID its first export gave it; created records count up from 0x800, these down from the top
    private uint KeywordId(string editorId)
    {
        lock (_lock)
        {
            if (!_keywordIds.TryGetValue(editorId, out var id))
            {
                _keywordIds[editorId] = id = _keywordIds.Values.Append(0x1000000u).Min() - 1;
            }
            return id;
        }
    }

    /// <param name="type">The kind of Edit.</param>
    /// <param name="writer">The writer ID to write it with; null to leave it out of patcher config exports.</param>
    public void ChooseFormat(EditType type, string? writer)
    {
        lock (_lock)
        {
            if (writer is null)
            {
                _formats.Remove(type);
            }
            else
            {
                _formats[type] = writer;
            }
        }
    }

    public ExportPlan Plan(ExportFormat format) =>
        RuleExports.Lift(
            ExportPlan.Make(Replay.Edits, WritersFor(format), KnownRecords(), format == ExportFormat.PatcherConfig ? Formats : null), Replay.Matched, RecordsOf, Modlist);

    /// <summary>What an export would change that runtime frameworks change back in game.</summary>
    /// <param name="format">What to write.</param>
    /// <param name="name">Base name for the plugin, as the export will use it.</param>
    public IReadOnlyList<RuntimeConflict> RuntimeConflicts(ExportFormat format, string name) =>
        Core.Export.RuntimeConflicts.Find(Plan(format), folder => Export(format, folder, name), KnownRecords(), Modlist, Modlist.ModOf, _patchers, RecordsOf);

    /// <param name="format">What to write.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="name">Base name for the plugin.</param>
    public ExportResult Export(ExportFormat format, string outputDirectory, string name) =>
        Exporter.Export(Plan(format), KnownRecords(), Modlist, outputDirectory, name, format == ExportFormat.PatcherConfig ? Patchers.GroupOf : null);

    private IReadOnlyList<AppliedEdit> RuntimeEffects(IRecordContext record) => RuntimeEffects(record, _runtime.Layers.Count);

    private IReadOnlyList<AppliedEdit> RuntimeEffects(IRecordContext record, int layers) => _runtime.Effects(record, layers);

    // every record of a type, the project's own included, for runtime layers that read across records
    private IReadOnlyList<IRecordContext> RecordsOf(string recordType) =>
        Records.FindKind(recordType) is { } kind ? Contexts(kind, Catalog(kind).Records) : [];

    private IRecordContext? Known(FormKey record)
    {
        lock (_lock)
        {
            return _contexts.GetValueOrDefault(record);
        }
    }

    private ReferencePlacement? Placement(FormKey reference) =>
        Records.ReferencesAsync().Result is var index && index.Find(reference) is { } found ? new ReferencePlacement(found.Cell, index.WorldspaceOf(found.Cell)) : null;

    private RecordContext? LoadOrderRecord(FormKey form, string recordType) =>
        Records.FindKind(recordType) is { } kind && Records.ResolveAmong([form], [kind]).GetValueOrDefault(form) is { } found
            ? Modlist.ContextOf(found.Record, found.Kind, found.Plugin)
            : null;

    private Dictionary<FormKey, IRecordContext> KnownRecords()
    {
        lock (_lock)
        {
            return _contexts.Where(c => c.Value is not null).ToDictionary(c => c.Key, c => c.Value!);
        }
    }

    private ReplayResult Change(Action change)
    {
        lock (_lock)
        {
            change();
            return Replay = Refresh();
        }
    }

    // creates the records the actions create, resolves every record the actions and their Edits name, then replays
    private ReplayResult Refresh()
    {
        var started = Since.Now();
        Ignore(_history.Actions.OfType<IgnoreRuleFiles>().SelectMany(i => i.Files).ToHashSet(StringComparer.OrdinalIgnoreCase));
        Create();
        Resolve(_history.Actions.SelectMany(ActionTargets.Of));
        var replay = ProjectReplay.Replay(
            _history.Actions, Patchers, k => _contexts.GetValueOrDefault(k), Modlist, RecordsOf);
        Resolve(replay.Edits.Select(e => e.Edit.Target));
        var result = _createProblems.Count == 0 ? replay : replay with { Problems = [.. replay.Problems, .. _createProblems] };
        Log.For("Replay").Replayed(_history.Actions.Count, result.Edits.Count, result.Problems.Count, started);
        return result;
    }

    // the frameworks opened again on the modlist without the files, when those change
    private void Ignore(HashSet<string> files)
    {
        if (files.SetEquals(_ignored))
        {
            return;
        }
        _ignored = files;
        _runtime = Chain();
    }

    // the runtime frameworks over the modlist without the files taken in, opened again on it when there are any; none with PluginsOnly
    private RuntimeChain Chain()
    {
        var visible = _ignored.Count == 0 ? (IModlistContext)Modlist : new HiddenFiles(Modlist, _ignored);
        if (PluginsOnly)
        {
            return new RuntimeChain([], visible, Modlist.ModOf, RecordsOf, () => _editsOn, _working);
        }
        var layers = _ignored.Count == 0 ? Patchers.RuntimeLayers : PatcherSessions.Open(_patchers, visible, _quiet).WithLayersRead().RuntimeLayers;
        return new RuntimeChain([.. layers], visible, Modlist.ModOf, RecordsOf, () => _editsOn, _working);
    }

    // replays actions not yet recorded, for some records only
    private ReplayResult Trial(IReadOnlyList<ProjectAction> actions, IReadOnlySet<FormKey> records)
    {
        Resolve([.. records, .. actions.SelectMany(ActionTargets.Of)]);
        return ProjectReplay.Replay(actions, Patchers, k => _contexts.GetValueOrDefault(k), Modlist, RecordsOf, records);
    }

    // each layer's rules are listed only when someone reads the debug log
    private void LogPatchers()
    {
        Log.For("Patchers").PatchersOpened(Patchers.Sessions.Count, Patchers.Failures.Count);
        var log = Log.For("RuntimeLayers");
        if (!log.IsEnabled(LogLevel.Debug))
        {
            return;
        }
        foreach (var layer in _runtime.Layers)
        {
            var problems = Untrusted.Try(() => layer.Problems) ?? [];
            log.LayerRead(layer.Info.Name, (Untrusted.Try(() => layer.Rules) ?? []).Count, problems.Count);
            foreach (var problem in problems)
            {
                log.LayerProblem(layer.Info.Name, problem);
            }
        }
    }

    private void Create()
    {
        var creates = ProjectRecords.Created(_history.Actions);
        if (creates.SequenceEqual(_creates))
        {
            return;
        }
        foreach (var gone in _created.Keys)
        {
            _contexts.Remove(gone);
        }
        var problems = new List<Problem>();
        _created = ProjectRecords.Build(Records.Data.Source.Release, Records.Kinds, creates, problems);
        foreach (var (key, record) in _created)
        {
            _contexts[key] = Modlist.ContextOf(record.Record, record.Kind, record.Plugin);
        }
        _creates = creates;
        _createProblems = problems;
    }

    // the records the actions name as resolved, those the project creates left out as their actions give their type
    private Dictionary<FormKey, string> RecordTypes()
    {
        var types = new Dictionary<FormKey, string>();
        foreach (var key in _history.Actions.SelectMany(ActionTargets.Of))
        {
            if (!_created.ContainsKey(key) && _contexts.GetValueOrDefault(key) is { } context)
            {
                types.TryAdd(key, context.RecordType);
            }
        }
        return types;
    }

    private void Resolve(IEnumerable<FormKey> records)
    {
        var missing = records.Where(k => !_contexts.ContainsKey(k)).ToHashSet();
        if (missing.Count == 0)
        {
            return;
        }
        var found = Records.Resolve(missing, Records.Kinds.Where(k => LikelyTargets.Contains(k.Name)), _storedTypes);
        foreach (var key in missing)
        {
            _contexts[key] = found.TryGetValue(key, out var record) ? Modlist.ContextOf(record.Record, record.Kind, record.Plugin) : null;
        }
    }
}
