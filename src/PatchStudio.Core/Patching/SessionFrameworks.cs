// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>The patchers opened for a session's modlist and the runtime frameworks the editor runs with them; a change makes a new one.</summary>
internal sealed class SessionFrameworks
{
    // the installed rule files, by the modlist as the frameworks read it
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IModlistContext, InstalledRuleFiles> InstalledFiles = [];

    private readonly Sources _sources;
    // each patcher's runtime layers as the chain runs them
    private readonly IReadOnlyList<(PatcherManifest Patcher, IReadOnlyList<IRuntimeLayer> Layers)> _read;

    private SessionFrameworks(
        Sources sources, PatcherSessions patchers, IReadOnlyList<(PatcherManifest Patcher, IReadOnlyList<IRuntimeLayer> Layers)> read, FrameworkLayers layers,
        RuntimeChain? before = null)
    {
        (_sources, Patchers, _read, Layers) = (sources, patchers, read, layers);
        Runtime = new RuntimeChain(
            [.. read.SelectMany(r => r.Layers).OrderBy(l => l.Info.Stage, RuntimeStage.GameOrder)], sources.Modlist, sources.Modlist.ModOf, sources.RecordsOf, sources.Edits,
            sources.Working, layers.Origin, before, sources.Created);
    }

    public PatcherSessions Patchers { get; }

    /// <summary>The order the game applies the project's sections in.</summary>
    public LayerOrder Order => field ??= LayerSections.Order(Patchers);

    /// <summary>The runtime frameworks over the modlist as installed, with the project's framework layers.</summary>
    public RuntimeChain Runtime { get; }

    /// <summary>The project's framework layers the frameworks read.</summary>
    public FrameworkLayers Layers { get; }

    /// <summary>What the installed frameworks do to the record, leaving out what they give from the project's framework layers, whose Edits the
    /// replay holds.</summary>
    /// <param name="record">The record.</param>
    /// <param name="edits">The project's Edits by record, as the frameworks are to read them.</param>
    public IEnumerable<AppliedEdit> Installed(IRecordContext record, ILookup<FormKey, AppliedEdit> edits) =>
        Runtime.Layers.Count == 0 ? [] : Runtime.Effects(record, Runtime.Layers.Count, edits).Where(e => !Layers.Gives(e.Origin));

    /// <summary>The installed rules the frameworks match to the record, leaving out the lines of the project's framework layers.</summary>
    /// <param name="record">The record.</param>
    /// <param name="edits">The project's Edits by record.</param>
    public IEnumerable<RecordRule> InstalledMatches(IRecordContext record, ILookup<FormKey, AppliedEdit> edits) =>
        Runtime.Matches(record, edits).Where(r => !Layers.Holds(r.Source));

    /// <summary>The patchers opened on the modlist; their frameworks' files are read now, failing a patcher whose files cannot be read.</summary>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="quiet">IDs of the patchers whose Recipes suggest nothing.</param>
    /// <param name="working">Told the work runtime layers do over many records.</param>
    /// <param name="recordsOf">Every record of a type, for runtime layers that read across records.</param>
    /// <param name="edits">The project's Edits by record.</param>
    /// <param name="pluginsOnly">Whether the rule files installed where frameworks read them are left unread.</param>
    /// <param name="created">The records the project creates, as a new object whenever they change; null when it creates none.</param>
    public static SessionFrameworks Open(
        IEnumerable<IPatcher> patchers, ModlistContext modlist, IReadOnlySet<string>? quiet, IProgress<RuntimeWork?>? working,
        Func<string, IReadOnlyList<IRecordContext>> recordsOf, Func<ILookup<FormKey, AppliedEdit>> edits, bool pluginsOnly = false, Func<IReadOnlyDictionary<FormKey, IRecordContext>?>? created = null)
    {
        var sources = new Sources([.. patchers], modlist, quiet, working, recordsOf, edits, created);
        return Opened(sources, sources.View(pluginsOnly));
    }

    private static SessionFrameworks Opened(Sources sources, IModlistContext read)
    {
        var sessions = PatcherSessions.Open(sources.Patchers, read, sources.Quiet).WithLayersRead();
        var opened = new SessionFrameworks(sources with { Read = read }, sessions, [.. sessions.Sessions.Select(s => (s.Patcher, LayersOf(s.Session)))], FrameworkLayers.None);
        opened.LogOpened();
        return opened;
    }

    /// <summary>The modlist as the frameworks read it: the installed rule files hidden when the project reads only plugins.</summary>
    public IModlistContext Read => _sources.Read;

    /// <summary>These frameworks when they already read the modlist so, else the patchers opened again over it with the project's framework layers.</summary>
    /// <param name="pluginsOnly">Whether the installed rule files are left unread.</param>
    /// <param name="cancel">Stops between patchers.</param>
    public SessionFrameworks Reading(bool pluginsOnly, CancellationToken cancel = default) =>
        _sources.View(pluginsOnly) is var read && ReferenceEquals(read, _sources.Read) ? this : Opened(_sources, read).With(Layers, cancel);

    /// <summary>These frameworks reading the project's framework layers: each patcher whose files changed opened again with them installed.</summary>
    /// <param name="layers">The layers as written.</param>
    /// <param name="cancel">Stops between patchers.</param>
    public SessionFrameworks With(FrameworkLayers layers, CancellationToken cancel)
    {
        var changed = layers.ChangedFrom(Layers);
        var over = layers.Over(_sources.Read);
        var read = new List<(PatcherManifest Patcher, IReadOnlyList<IRuntimeLayer> Layers)>();
        foreach (var (patcher, kept) in _read)
        {
            cancel.ThrowIfCancellationRequested();
            var writes = Patchers.Sessions.First(s => s.Patcher.Id == patcher.Id).Session.Writers.Any(w => changed.Contains(w.Info.Id));
            read.Add((patcher, kept.Count > 0 && writes ? Reopened(patcher, over) ?? kept : kept));
        }
        return new SessionFrameworks(_sources, Patchers, read, layers, Runtime);
    }

    /// <summary>These frameworks as they last read the project's framework layers, whose Edits in the replay could not be written or read.</summary>
    /// <param name="replay">The replay.</param>
    /// <param name="error">What went wrong.</param>
    public SessionFrameworks Failing(ReplayResult replay, Problem error) => new(_sources, Patchers, _read, Layers.Failing(replay, Patchers.Writers, error), Runtime);

    /// <summary>A print of the rule files installed for the runtime frameworks that change records of the types, as the frameworks read the modlist.</summary>
    /// <param name="types">The record types; every type when null.</param>
    public string RuleFilesPrint(IReadOnlySet<string>? types) =>
        InstalledFiles.GetValue(_sources.Read, read => new InstalledRuleFiles(Patchers, read, _sources.Modlist)).Print(types);

    /// <summary>The patchers offering runtime layers, found without reading their files.</summary>
    public IReadOnlyList<PatcherManifest> RuleSources =>
        [.. Patchers.Sessions.Where(s => Untrusted.Run(() => s.Session.HasRuntimeLayers).TryGet(out var has, out _) && has).Select(s => s.Patcher)];

    /// <summary>The installed rule lines runtime frameworks do not reproduce, per layer and kind of reason.</summary>
    public IReadOnlyList<FrameworkLinesUnread> BaselineProblems =>
    [
        .. Patchers.RuntimeLayers.SelectMany(l => ProblemsOf(l).GroupBy(p => p.Kind).OrderBy(g => g.Key)
            .Select(g => new FrameworkLinesUnread(
                l.Info.Name, g.Key, [.. g.Select(p => p.Text)], [.. g.SelectMany(p => p.Files).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal)]))),
    ];

    /// <summary>The runtime frameworks run, by name, in the order they patch.</summary>
    public IReadOnlyList<string> Names => [.. Runtime.Layers.Select(l => l.Info.Name)];

    /// <summary>Every rule the runtime frameworks have installed, in the order they patch, each with its framework, mod and line.</summary>
    public IReadOnlyList<RecordRule> InstalledRules() =>
    [
        .. Patchers.RuntimeLayers.SelectMany(layer => (Untrusted.Try(() => layer.Rules.ToList()) ?? [])
            .Where(r => r.Source is not null)
            .Select(r => new RecordRule(layer.Info.Name, _sources.Modlist.ModOf(r.Source!.Path), r.Source, [.. r.Changes.Select(c => new MatchedChange(c))]))),
    ];

    /// <summary>How many installed rules test NPCs for each group, the most tested first, groups tested alike in order of their forms.</summary>
    public IReadOnlyList<(Contract.Rules.NpcGroup Group, int Rules)> NpcGroups() =>
    [
        .. Patchers.RuntimeLayers.SelectMany(layer => Untrusted.Try(() => layer.NpcGroups.ToList()) ?? [])
            .CountBy(g => g)
            .OrderByDescending(c => c.Value)
            .ThenBy(c => c.Key.Form.ModKey.FileName.String, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.Key.Form.ID)
            .ThenBy(c => c.Key.Kind)
            .Select(c => (c.Key, c.Value)),
    ];

    /// <summary>Every installed rule file not taken in, in the order the frameworks patch; files a patcher cannot read are left out.</summary>
    /// <param name="patcher">The ID of the one patcher whose files to read; every patcher's when null.</param>
    public IReadOnlyList<Import.RuleFile> RuleFiles(string? patcher) =>
        Import.RuleImport.Files(Written(Patchers.Sessions.Where(s => patcher is null || s.Patcher.Id == patcher)), _sources.Modlist.ModOf);

    /// <summary>The rule files in a folder laid out as a data folder, read by every framework as if installed, in the order the frameworks patch.</summary>
    /// <param name="folder">The folder on disk; its name stands for the files' mod.</param>
    public IReadOnlyList<Import.RuleFile> RuleFilesIn(string folder)
    {
        var mod = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        var opened = PatcherSessions.Open(_sources.Patchers, OverlaidFiles.Folder(_sources.Modlist, folder), _sources.Quiet).WithLayersRead();
        return Import.RuleImport.Files(Written(opened.Sessions), _ => mod);
    }

    /// <summary>The rule files of the ones picked that one patcher reads, each at its data path, its folder on disk standing for its mod.</summary>
    /// <param name="patcher">The patcher's ID.</param>
    /// <param name="placed">The file on disk at each data path.</param>
    public IReadOnlyList<Import.RuleFile> RuleFilesPicked(string patcher, IReadOnlyDictionary<string, string> placed)
    {
        var onDisk = placed.ToDictionary(p => DataPath.Normalize(p.Key), p => p.Value, StringComparer.OrdinalIgnoreCase);
        var opened = PatcherSessions.Open(_sources.Patchers.Where(p => p.Manifest.Id == patcher), OverlaidFiles.Picked(_sources.Modlist, onDisk), _sources.Quiet).WithLayersRead();
        return
        [
            .. Import.RuleImport.Files(Written(opened.Sessions), p => onDisk.TryGetValue(DataPath.Normalize(p), out var file) ? Path.GetFileName(Path.GetDirectoryName(file)) : null)
                .Where(f => onDisk.ContainsKey(DataPath.Normalize(f.Path))),
        ];
    }

    // each runtime layer in game order with the writer of its patcher
    private static IEnumerable<(IRuntimeLayer Layer, string? Writer)> Written(IEnumerable<(PatcherManifest Patcher, IPatcherSession Session)> sessions) =>
        sessions.SelectMany(s => LayersOf(s.Session).Select(l => (Layer: l, Writer: Untrusted.Try(() => s.Session.Writers is [var first, ..] ? first.Info.Id : null))))
            .OrderBy(l => l.Layer.Info.Stage, RuntimeStage.GameOrder);

    /// <summary>Where a patcher's frameworks read rule files; null when it reads none a user could pick or is not open.</summary>
    public RuleFilePlaces? RuleFilePlaces(string patcher) =>
        Patchers.PlacesOf(patcher);

    /// <summary>How many runtime layers to run for what a record list shows: up to the last that can change a name, or slots where the type has them.</summary>
    // slots need the layers up to the last that can change them, since a slot change can depend on what earlier layers did
    public int ListedLayers(bool slotted) =>
        Runtime.Layers.Select((l, i) => l.Info.Changes.Contains(typeof(SetName)) || l.Info.Changes.Contains(typeof(AddNameTag))
            || (slotted && (l.Info.Changes.Contains(typeof(AddBipedSlot)) || l.Info.Changes.Contains(typeof(RemoveBipedSlot)))) ? i + 1 : 0).DefaultIfEmpty().Max();

    /// <summary>Whether a runtime layer run for what a record list shows can change what it shows of records of the type: their names, or their slots
    /// where the list shows slots.</summary>
    /// <param name="type">The records' own type.</param>
    /// <param name="slotted">Whether the list shows slots.</param>
    public bool ListedChange(RecordKind type, bool slotted) =>
        Runtime.Layers.Take(ListedLayers(slotted)).Any(l => (l.Info.Types is null || l.Info.Types.Contains(type.Name))
            && ((type.Named && (l.Info.Changes.Contains(typeof(SetName)) || l.Info.Changes.Contains(typeof(AddNameTag))))
                || (slotted && type.Slotted && (l.Info.Changes.Contains(typeof(AddBipedSlot)) || l.Info.Changes.Contains(typeof(RemoveBipedSlot))))));

    /// <summary>Whether a runtime layer run for what a record list shows reads records of a type a change touched, and what it reads changes records of
    /// the type shown, so the change may change what the list shows of every one.</summary>
    /// <param name="shown">The type the list shows; null for every type.</param>
    /// <param name="slotted">Whether the list shows slots.</param>
    /// <param name="touched">Whether the change touched records of the type.</param>
    public bool ListedLayersRead(string? shown, bool slotted, Func<string, bool> touched) => AnyReads([.. Runtime.Layers.Take(ListedLayers(slotted))], shown, touched);

    /// <summary>Whether a runtime layer reads records of a type a change touched, and what it reads can change what the frameworks give records of the
    /// type, so the change may change that for every one.</summary>
    /// <param name="type">The records' type; null for every type.</param>
    /// <param name="touched">Whether the change touched records of the type.</param>
    public bool LayersRead(string? type, Func<string, bool> touched) => AnyReads([.. Runtime.Layers], type, touched);

    private static bool AnyReads(List<IRuntimeLayer> layers, string? shown, Func<string, bool> touched) =>
        layers.Select((l, i) => (Layer: l, Index: i)).Any(l => l.Layer.Info.Reads is { } reads && reads.Any(touched) && Reaches(layers, l.Index, shown));

    // whether what the layer reads can change records of the type shown, on them or through a later layer reading the records it changes
    private static bool Reaches(List<IRuntimeLayer> layers, int layer, string? shown) =>
        layers[layer].Info.ReadsChange is not { } changes || shown is null || changes.Contains(shown)
        || Enumerable.Range(layer + 1, layers.Count - layer - 1).Any(later => layers[later].Info.Reads is { } reads && reads.Overlaps(changes) && Reaches(layers, later, shown));

    // each layer's rules are listed only when someone reads the debug log
    private void LogOpened()
    {
        Log.For("Patchers").PatchersOpened(Patchers.Sessions.Count, Patchers.Failures.Count);
        var log = Log.For("RuntimeLayers");
        if (!log.IsEnabled(LogLevel.Debug))
        {
            return;
        }
        foreach (var layer in Patchers.RuntimeLayers)
        {
            var problems = ProblemsOf(layer);
            log.LayerRead(layer.Info.Name, (Untrusted.Try(() => layer.Rules) ?? []).Count, problems.Count);
            foreach (var problem in problems)
            {
                log.LayerProblem(layer.Info.Name, problem.Text);
            }
        }
    }

    private static IReadOnlyList<UnreadLines> ProblemsOf(IRuntimeLayer layer) => Untrusted.Try(() => layer.Problems) ?? [];

    private static IReadOnlyList<IRuntimeLayer> LayersOf(IPatcherSession session) => Untrusted.Try(() => session.RuntimeLayers) ?? [];

    // null when the patcher fails to open or read its files with the layers installed
    private IReadOnlyList<IRuntimeLayer>? Reopened(PatcherManifest patcher, IModlistContext over)
    {
        var opened = PatcherSessions.Open(_sources.Patchers.Where(p => p.Manifest.Id == patcher.Id), over, _sources.Quiet).WithLayersRead();
        if (opened.Sessions is [var only])
        {
            return LayersOf(only.Session);
        }
        foreach (var failure in opened.Failures)
        {
            Log.For("RuntimeLayers").LayersFailed(patcher.Id, failure.Error);
        }
        return null;
    }

    // Read: the view the patchers were opened over, one of View's
    private sealed record Sources(
        IReadOnlyList<IPatcher> Patchers, ModlistContext Modlist, IReadOnlySet<string>? Quiet, IProgress<RuntimeWork?>? Working,
        Func<string, IReadOnlyList<IRecordContext>> RecordsOf, Func<ILookup<FormKey, AppliedEdit>> Edits, Func<IReadOnlyDictionary<FormKey, IRecordContext>?>? Created)
    {
        private readonly Lazy<RuleFilesHidden> _pluginsOnly = new(() => new RuleFilesHidden(Modlist, [.. PatcherSessions.Places(Patchers).Values]));

        public IModlistContext Read { get; init; } = Modlist;

        // the modlist as a project reading only plugins or every file sees it, the same object each time
        public IModlistContext View(bool pluginsOnly) => pluginsOnly ? _pluginsOnly.Value : Modlist;
    }
}
