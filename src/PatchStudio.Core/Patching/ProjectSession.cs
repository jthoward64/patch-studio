// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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
    private readonly Guid _modlistId;
    private readonly SessionRecords _records;
    private readonly SessionHistory _history;
    private readonly SessionExport _export;
    private readonly RuleIntake _intake;
    // null when the session has no coverage
    private readonly Lazy<SessionCoverage>? _coverage;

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
            data, Records.Catalog(Records.Kind("Keyword")), _coverage is { } coverage ? () => coverage.Value : null, usage.On, effects, Records.IsRecordType, editorIds.Named,
            LoadOrderRecord, Records.LinkValues, Placement, Records.FormsOf, options.OffersMissing);
        // read ahead, off the session's thread
        _ = Task.Run(() =>
        {
            usage.On("Armor");
            usage.On("Weapon");
        });
        var races = Records.Kind("Race");
        Skeletons = new Skeletons(Modlist.OpenFile, data.Source.Release, () => Records.Records(races, Records.Catalog(races).Records).Values.SelectMany(ModelFiles.SkeletonsOf));
        _records = new SessionRecords(Records, Modlist, project.RecordTypes, () => Replay);
        IReadOnlyList<IPatcher> installed = [.. patchers];
        progress?.Report(OpenStage.OpeningPatchers);
        _history = new SessionHistory(
            project.Actions, _records, Modlist, edits => SessionFrameworks.Open(installed, Modlist, project.PluginsOnly, options.QuietPatchers, working, _records.Of, edits));
        _export = new SessionExport(data, Records, project, Modlist, _records, installed, () => _history.State);
        _intake = new RuleIntake(_records, Modlist, () => Patchers);
        progress?.Report(OpenStage.Replaying);
        _history.Start();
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

    public PatcherSessions Patchers => _history.State.Frameworks.Patchers;

    /// <summary>The built-in plugin writer, then those the patchers contribute.</summary>
    public IReadOnlyList<IWriter> Writers => _export.Writers;

    /// <summary>
    /// Whether the editor reads only plugins, leaving every installed framework file unread, so runtime frameworks' rules are no part of the records; saved with the
    /// project. Turned off, the frameworks' files are read then, failing a patcher whose files cannot be read.
    /// </summary>
    public bool PluginsOnly
    {
        get => _history.State.Frameworks.PluginsOnly;
        set => _history.PluginsOnly(value);
    }

    /// <summary>The patchers offering runtime layers, found without reading their files, to take rule files in from.</summary>
    public IReadOnlyList<PatcherManifest> RuleSources => _history.State.Frameworks.RuleSources;

    /// <summary>What runtime frameworks' installed rules cannot be reproduced, per layer.</summary>
    public IReadOnlyList<(string Layer, IReadOnlyList<string> Problems)> BaselineProblems => _history.State.Frameworks.BaselineProblems;

    /// <summary>The runtime frameworks the editor runs, by name, in the order they patch; none with <see cref="PluginsOnly"/>.</summary>
    public IReadOnlyList<string> Frameworks => _history.State.Frameworks.Names;

    /// <summary>Those of the records a runtime framework changes; none with <see cref="PluginsOnly"/>.</summary>
    /// <param name="kind">The records' type.</param>
    /// <param name="records">The records to look through.</param>
    /// <param name="framework">The framework, as <see cref="Frameworks"/> names it.</param>
    public IReadOnlySet<FormKey> ChangedBy(RecordKind kind, IReadOnlyList<RecordSummary> records, string framework)
    {
        var state = _history.State;
        HashSet<FormKey> changed = [.. Contexts(kind, records).Where(r => RuntimeEffects(state, r).Any(e => e.Origin is RuntimeOrigin { } origin && origin.Framework == framework)).Select(r => r.FormKey)];
        return changed;
    }

    /// <summary>Those of the records that pass the filter once runtime frameworks and then the project's Edits apply.</summary>
    public IReadOnlySet<FormKey> Passing(RecordKind kind, IReadOnlyList<RecordSummary> records, Contract.Rules.RuleFilter filter)
    {
        var match = filter.Compile(Modlist);
        return Effective(_history.State, kind, records).AsParallel().Where(r => match(EffectiveContext.From(r, Modlist)) == true).Select(r => r.FormKey).ToHashSet();
    }

    /// <summary>The editor IDs of the keywords the records carry once runtime frameworks and then the project's Edits apply, those the load order lacks included, in order.</summary>
    public IReadOnlyList<string> KeywordsOn(RecordKind kind, IReadOnlyList<RecordSummary> records) =>
    [
        .. Effective(_history.State, kind, records)
            .SelectMany(r => EffectiveContext.From(r, Modlist).KeywordRefs)
            .Distinct()
            .Select(k => k switch
            {
                KeywordForm form => Modlist.KeywordEditorId(form.FormKey),
                RuntimeKeyword runtime => runtime.EditorId,
                _ => null,
            })
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase),
    ];

    /// <summary>The groups of the Traits that apply to any of the records.</summary>
    public IReadOnlyList<TraitGroup> TraitGroupsOn(RecordKind kind, IReadOnlyList<RecordSummary> records) => TraitGroups.On(Patchers, Contexts(kind, records));

    /// <summary>Those of the records with a Trait of the group, applied or present once runtime frameworks and then the project's Edits apply.</summary>
    public IReadOnlySet<FormKey> WithTraitOf(RecordKind kind, IReadOnlyList<RecordSummary> records, string group)
    {
        var state = _history.State;
        return TraitGroups.Having(state.Frameworks.Patchers, state.Replay, Effective(state, kind, records), group);
    }

    /// <summary>What runtime frameworks do to the record; nothing with <see cref="PluginsOnly"/>.</summary>
    public IReadOnlyList<AppliedEdit> Baseline(IRecordContext record) => RuntimeEffects(_history.State, record);

    /// <summary>What Recipes suggest for records and what taking it means, as <see cref="RunRecipes(IReadOnlyList{IRecordContext}, SuggestionAsk, IProgress{int}?, CancellationToken)"/>.</summary>
    public RecipeRun RunRecipes(IReadOnlyList<IRecordContext> records, SuggestionAsk ask, CancellationToken cancel = default) => RunRecipes(records, ask, null, cancel);

    /// <summary>What Recipes suggest for records and what taking it means, on the project as it stands.</summary>
    /// <param name="records">The records, read through <see cref="Contexts"/>.</param>
    /// <param name="ask">Which Recipes, and how.</param>
    /// <param name="done">Told how many records the Recipes are done with each time they are done with one, from the thread that asked them.</param>
    /// <param name="cancel">Stops the work with an <see cref="OperationCanceledException"/>.</param>
    public RecipeRun RunRecipes(IReadOnlyList<IRecordContext> records, SuggestionAsk ask, IProgress<int>? done, CancellationToken cancel = default)
    {
        var state = _history.State;
        return RecipeRuns.Run(state.Frameworks.Patchers, state.Replay, records, Modlist, r => RuntimeEffects(state, r), ask, done, cancel);
    }

    /// <summary>Every rule the runtime frameworks have installed, in the order they patch, each with its framework, mod and line.</summary>
    public IReadOnlyList<RecordRule> InstalledRules() => _history.State.Frameworks.InstalledRules();

    /// <summary>How many installed rules test NPCs for each group, the most tested first.</summary>
    public IReadOnlyList<(Contract.Rules.NpcGroup Group, int Rules)> NpcGroups() => _history.State.Frameworks.NpcGroups();

    /// <summary>The installed rule files the project has taken in, by path in the data folder, which its frameworks no longer read in the editor.</summary>
    public IReadOnlySet<string> TakenIn => _history.State.Frameworks.Ignored;

    /// <summary>Every installed rule file the project has not taken in, in the order the frameworks patch; files a patcher cannot read are left out.</summary>
    /// <param name="patcher">The ID of the one patcher whose files to read; every patcher's when null.</param>
    public IReadOnlyList<Import.RuleFile> RuleFiles(string? patcher = null) => _history.State.Frameworks.RuleFiles(patcher);

    /// <summary>The rule files in a folder laid out as a data folder, read by every framework as if installed, in the order the frameworks patch.</summary>
    /// <param name="folder">The folder on disk; its name stands for the files' mod.</param>
    public IReadOnlyList<Import.RuleFile> RuleFilesIn(string folder) => _history.State.Frameworks.RuleFilesIn(folder);

    /// <summary>The files with an added keyword that a Trait adds alone on every record its rule matches become that Trait.</summary>
    /// <param name="files">Files <see cref="RuleFiles"/> listed, in its order.</param>
    /// <param name="progress">The share of the rules worked out so far.</param>
    public IReadOnlyList<Import.RuleFile> Promote(IReadOnlyList<Import.RuleFile> files, IProgress<double>? progress = null) => _intake.Promote(files, progress);

    /// <summary>The actions taking the files in whole, as <see cref="Promote"/> leaves them.</summary>
    /// <param name="files">Files <see cref="RuleFiles"/> listed, in its order.</param>
    public IReadOnlyList<ProjectAction> ImportActions(IReadOnlyList<Import.RuleFile> files) => _intake.ImportActions(files);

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

    /// <summary>The rules touching the record: the project's own, then those runtime frameworks match unless <see cref="PluginsOnly"/>.</summary>
    /// <remarks>A change a later rule's change to the same part overrides names that rule; frameworks apply after the project's own.</remarks>
    public IReadOnlyList<RecordRule> Rules(IRecordContext record)
    {
        var state = _history.State;
        return RuleOverrides.Mark<RecordRule>(
            [
                .. state.Replay.EditsOn[record.FormKey].Select(e => e.Origin).OfType<ProjectOrigin>().Select(o => o.Rule).Distinct()
                    .Select(r => new RecordRule(null, null, null, [.. r.Changes.Select(c => new MatchedChange(c))], Own: r)),
                .. state.Frameworks.Runtime.Matches(record, state.Replay.EditsOn),
            ],
            r => r.Source, r => r.Decided, r => r.Changes, (r, changes) => r with { Changes = changes });
    }

    /// <summary>The project's Edits as the current actions produce them.</summary>
    public ReplayResult Replay => _history.State.Replay;

    /// <summary>Counts each change to <see cref="Replay"/>, for what is worked out from the project's Edits to know it is out of date.</summary>
    public long EditVersion => _history.State.EditVersion;

    /// <summary>The records the project creates, as its actions last made them.</summary>
    public IReadOnlySet<FormKey> Created => _records.Created;

    /// <summary>The project as it stands, with where each record its actions name was found, as a project file stores it.</summary>
    public Project Project
    {
        get
        {
            var project = Stored();
            return project with { RecordTypes = _records.TypesOf(project.Actions.SelectMany(ActionTargets.Of)) };
        }
    }

    /// <summary>The actions <see cref="Replay"/> replays, oldest first.</summary>
    public IReadOnlyList<ProjectAction> Actions => _history.State.Actions;

    /// <summary>Whether the project as it stands is the project given, as <see cref="Projects.Project.SameAs"/> tells.</summary>
    public bool SameAs(Project other) => Stored().SameAs(other);

    public bool CanUndo => _history.CanUndo;

    public bool CanRedo => _history.CanRedo;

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

    public ReplayResult Undo(IProgress<ChangeProgress>? progress = null) => _history.Undo(progress);

    public ReplayResult Redo(IProgress<ChangeProgress>? progress = null) => _history.Redo(progress);

    /// <summary>Every record of a type: the load order's, then those the project creates, named as the project names them.</summary>
    public RecordCatalog Catalog(RecordKind kind) => _records.Catalog(kind);

    /// <summary>The placed references of base objects; the first call reads every active plugin's references.</summary>
    public async Task<IReadOnlyList<IndexedReference>> ReferencesOf(IReadOnlyCollection<FormKey> bases)
    {
        var index = await Records.ReferencesAsync().ConfigureAwait(false);
        return [.. bases.SelectMany(index.Of)];
    }

    /// <summary>Contexts for records of one type, as Traits see them.</summary>
    public IReadOnlyList<IRecordContext> Contexts(RecordKind kind, IEnumerable<RecordSummary> records) => _records.Contexts(kind, records);

    /// <summary>The records as <see cref="Baseline"/> and then the project's Edits leave what a record list shows of them: name, and slots for a
    /// type with them.</summary>
    /// <returns>Only records whose name or slots something could change; for a type without slots, those an Edit or a runtime framework renames.</returns>
    public IReadOnlyList<IRecordContext> Listed(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var state = _history.State;
        var layers = state.Frameworks.ListedLayers(kind.Slotted);
        List<RecordSummary> wanted = [.. records.Where(r => kind.Slotted || layers > 0 || state.Replay.EditsOn.Contains(r.FormKey))];
        return wanted.Count == 0 ? [] : TraitStates.Effective(state.Replay, Contexts(kind, wanted), Modlist, r => state.Frameworks.Runtime.Effects(r, layers, state.Replay.EditsOn));
    }

    /// <summary>The records whose name or slots <see cref="Listed"/> gives may differ after a change.</summary>
    /// <param name="kind">The records' type.</param>
    /// <param name="replay">What the change replayed to.</param>
    /// <returns>Those the change touched; null when any may differ.</returns>
    public IReadOnlySet<FormKey>? Relisted(RecordKind kind, ReplayResult replay) =>
        replay.Changed is { } changed && !_history.State.Frameworks.ListedLayersRead(kind.Slotted) ? changed : null;

    /// <summary>The record after the plugins: with each runtime framework that changes it in turn, then with the project's Edits.</summary>
    /// <param name="record">The record, read earlier through <see cref="Contexts"/> or resolution.</param>
    /// <param name="editsName">The name of the Edits layer.</param>
    public RecordLayers Layers(FormKey record, string editsName)
    {
        var keywords = new PreviewKeywords(Modlist);
        var layers = new List<(string, IMajorRecordGetter)>();
        if (_records.Known(record) is { } context)
        {
            var state = _history.State;
            var applied = new List<Edit>();
            // the chain runs frameworks in order, so grouping keeps it
            foreach (var stage in RuntimeEffects(state, context).GroupBy(e => e.Origin is RuntimeOrigin runtime ? runtime.Framework : ""))
            {
                applied.AddRange(stage.Select(e => e.Edit));
                layers.Add((stage.Key, EditPreview.Of(context, [.. applied], Modlist, keywords)));
            }
            var edits = state.Replay.EditsOn[record].Select(e => e.Edit).ToList();
            if (edits.Count > 0)
            {
                layers.Add((editsName, EditPreview.Of(context, [.. applied, .. edits], Modlist, keywords)));
            }
        }
        return new RecordLayers(layers, form => Modlist.KeywordEditorId(form) ?? keywords.EditorId(form));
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
        var applied = Applied(_history.State, context);
        return new RecordOverview(EffectiveContext.Of(context, [.. applied.Select(e => e.Edit)], Modlist), KeywordSources.Of(context, applied, Modlist));
    }

    /// <summary>The writers an export in the format writes with, most preferred first.</summary>
    public IReadOnlyList<IWriter> WritersFor(ExportFormat format) => _export.WritersFor(format);

    /// <summary>The writer ID chosen for each kind of Edit a patcher config export writes.</summary>
    public IReadOnlyDictionary<EditType, string> Formats => _export.Formats;

    /// <param name="type">The kind of Edit.</param>
    /// <param name="writer">The writer ID to write it with; null to leave it out of patcher config exports.</param>
    public void ChooseFormat(EditType type, string? writer) => _export.ChooseFormat(type, writer);

    public ExportPlan Plan(ExportFormat format) => _export.Plan(format);

    /// <summary>What an export would change that runtime frameworks change back in game.</summary>
    /// <param name="format">What to write.</param>
    /// <param name="name">Base name for the plugin, as the export will use it.</param>
    public IReadOnlyList<RuntimeConflict> RuntimeConflicts(ExportFormat format, string name) => _export.RuntimeConflicts(format, name);

    /// <param name="format">What to write.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="name">Base name for the plugin.</param>
    public ExportResult Export(ExportFormat format, string outputDirectory, string name) => _export.Export(format, outputDirectory, name);

    private static IReadOnlyList<AppliedEdit> RuntimeEffects(SessionState state, IRecordContext record) =>
        state.Frameworks.Runtime.Effects(record, state.Frameworks.Runtime.Layers.Count, state.Replay.EditsOn);

    private IReadOnlyList<IRecordContext> Effective(SessionState state, RecordKind kind, IReadOnlyList<RecordSummary> records) =>
        TraitStates.Effective(state.Replay, Contexts(kind, records), Modlist, r => RuntimeEffects(state, r));

    // what the game does to the record, whether or not the panels show the baseline
    private static List<AppliedEdit> Applied(SessionState state, IRecordContext record) => [.. RuntimeEffects(state, record), .. state.Replay.EditsOn[record.FormKey]];

    private ReferencePlacement? Placement(FormKey reference) =>
        Records.ReferencesAsync().Result is var index && index.Find(reference) is { } found ? new ReferencePlacement(found.Cell, index.WorldspaceOf(found.Cell)) : null;

    private RecordContext? LoadOrderRecord(FormKey form, string recordType) =>
        Records.FindKind(recordType) is { } kind && Records.ResolveAmong([form], [kind]).GetValueOrDefault(form) is { } found
            ? Modlist.ContextOf(found.Record, found.Kind, found.Plugin)
            : null;

    // the project without where its records were found, which only opening it again uses
    private Project Stored()
    {
        var (actions, pluginsOnly) = _history.Saved;
        return new Project(_modlistId, actions) { Formats = _export.Formats, KeywordIds = _export.KeywordIds, PluginsOnly = pluginsOnly };
    }
}
