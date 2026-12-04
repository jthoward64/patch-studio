// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The patchers opened for a session's modlist and the runtime frameworks the editor runs with them; a change makes a new one.</summary>
internal sealed class SessionFrameworks
{
    private readonly Sources _sources;

    private SessionFrameworks(Sources sources, PatcherSessions patchers, IReadOnlySet<string> ignored, bool pluginsOnly)
    {
        (_sources, Patchers, Ignored, PluginsOnly) = (sources, patchers, ignored, pluginsOnly);
        Runtime = Chain();
    }

    public PatcherSessions Patchers { get; }

    /// <summary>The runtime frameworks over the modlist without the files taken in; none with <see cref="PluginsOnly"/>.</summary>
    public RuntimeChain Runtime { get; }

    /// <summary>The installed rule files the project's actions took in, which the runtime frameworks run without.</summary>
    public IReadOnlySet<string> Ignored { get; }

    /// <summary>Whether the editor reads only plugins, leaving every installed framework file unread.</summary>
    public bool PluginsOnly { get; }

    /// <summary>The patchers opened on the modlist; their frameworks' files are read now, failing a patcher whose files cannot be read, unless
    /// <paramref name="pluginsOnly"/>.</summary>
    /// <param name="patchers">The installed patchers.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="pluginsOnly">Whether the editor reads only plugins.</param>
    /// <param name="quiet">IDs of the patchers whose Recipes suggest nothing.</param>
    /// <param name="working">Told the work runtime layers do over many records.</param>
    /// <param name="recordsOf">Every record of a type, for runtime layers that read across records.</param>
    /// <param name="edits">The project's Edits by record.</param>
    public static SessionFrameworks Open(
        IEnumerable<IPatcher> patchers, ModlistContext modlist, bool pluginsOnly, IReadOnlySet<string>? quiet, IProgress<RuntimeWork?>? working,
        Func<string, IReadOnlyList<IRecordContext>> recordsOf, Func<ILookup<FormKey, AppliedEdit>> edits)
    {
        List<IPatcher> installed = [.. patchers];
        var sources = new Sources(installed, PatcherSessions.Open(installed, modlist, quiet), modlist, quiet, working, recordsOf, edits);
        var opened = new SessionFrameworks(sources, sources.For(pluginsOnly), new HashSet<string>(), pluginsOnly);
        opened.LogOpened();
        return opened;
    }

    /// <summary>These frameworks run without the files instead; this when those are the files already.</summary>
    public SessionFrameworks WithIgnored(HashSet<string> files) =>
        files.SetEquals(Ignored) ? this : new SessionFrameworks(_sources, Patchers, files, PluginsOnly);

    /// <summary>These frameworks with the setting, the patchers as opening with it would leave them; turned off, the frameworks' files are read now.</summary>
    public SessionFrameworks WithPluginsOnly(bool pluginsOnly)
    {
        if (pluginsOnly == PluginsOnly)
        {
            return this;
        }
        var next = new SessionFrameworks(_sources, _sources.For(pluginsOnly), Ignored, pluginsOnly);
        if (!pluginsOnly)
        {
            next.LogOpened();
        }
        return next;
    }

    /// <summary>The patchers offering runtime layers, found without reading their files.</summary>
    public IReadOnlyList<PatcherManifest> RuleSources =>
        [.. Patchers.Sessions.Where(s => Untrusted.Run(() => s.Session.HasRuntimeLayers).TryGet(out var has, out _) && has).Select(s => s.Patcher)];

    /// <summary>What runtime frameworks' installed rules cannot be reproduced, per layer.</summary>
    public IReadOnlyList<(string Layer, IReadOnlyList<string> Problems)> BaselineProblems =>
        [.. Runtime.Layers.Select(l => (Layer: l.Info.Name, Problems: ProblemsOf(l))).Where(p => p.Problems.Count > 0)];

    /// <summary>The runtime frameworks run, by name, in the order they patch.</summary>
    public IReadOnlyList<string> Names => [.. Runtime.Layers.Select(l => l.Info.Name)];

    /// <summary>Every rule the runtime frameworks have installed, in the order they patch, each with its framework, mod and line.</summary>
    public IReadOnlyList<RecordRule> InstalledRules() =>
    [
        .. Runtime.Layers.SelectMany(layer => (Untrusted.Try(() => layer.Rules.ToList()) ?? [])
            .Where(r => r.Source is not null)
            .Select(r => new RecordRule(layer.Info.Name, _sources.Modlist.ModOf(r.Source!.Path), r.Source, [.. r.Changes.Select(c => new MatchedChange(c))]))),
    ];

    /// <summary>How many installed rules test NPCs for each group, the most tested first, groups tested alike in order of their forms.</summary>
    public IReadOnlyList<(Contract.Rules.NpcGroup Group, int Rules)> NpcGroups() =>
    [
        .. Runtime.Layers.SelectMany(layer => Untrusted.Try(() => layer.NpcGroups.ToList()) ?? [])
            .CountBy(g => g)
            .OrderByDescending(c => c.Value)
            .ThenBy(c => c.Key.Form.ModKey.FileName.String, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.Key.Form.ID)
            .ThenBy(c => c.Key.Kind)
            .Select(c => (c.Key, c.Value)),
    ];

    /// <summary>Every installed rule file not taken in, in the order the frameworks patch; files a patcher cannot read are left out.</summary>
    /// <param name="patcher">The ID of the one patcher whose files to read; every patcher's when null.</param>
    public IReadOnlyList<Import.RuleFile> RuleFiles(string? patcher)
    {
        var layers = Patchers.Sessions.Where(s => patcher is null || s.Patcher.Id == patcher)
            .SelectMany(s => Untrusted.Try(() => s.Session.RuntimeLayers) ?? [])
            .OrderBy(l => l.Info.Stage, RuntimeStage.GameOrder);
        return Import.RuleImport.Files(layers, _sources.Modlist.ModOf, Ignored);
    }

    /// <summary>The rule files in a folder laid out as a data folder, read by every framework as if installed, in the order the frameworks patch.</summary>
    /// <param name="folder">The folder on disk; its name stands for the files' mod.</param>
    public IReadOnlyList<Import.RuleFile> RuleFilesIn(string folder)
    {
        var mod = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        var layers = PatcherSessions.Open(_sources.Patchers, OverlaidFiles.Folder(_sources.Modlist, folder), _sources.Quiet).WithLayersRead().RuntimeLayers;
        return Import.RuleImport.Files(layers, _ => mod, new HashSet<string>());
    }

    /// <summary>The rule files of the ones picked that one patcher reads, each at its data path, its folder on disk standing for its mod.</summary>
    /// <param name="patcher">The patcher's ID.</param>
    /// <param name="placed">The file on disk at each data path.</param>
    public IReadOnlyList<Import.RuleFile> RuleFilesPicked(string patcher, IReadOnlyDictionary<string, string> placed)
    {
        var onDisk = placed.ToDictionary(p => DataPath.Normalize(p.Key), p => p.Value, StringComparer.OrdinalIgnoreCase);
        var layers = PatcherSessions.Open(_sources.Patchers.Where(p => p.Manifest.Id == patcher), OverlaidFiles.Picked(_sources.Modlist, onDisk), _sources.Quiet)
            .WithLayersRead().RuntimeLayers;
        return
        [
            .. Import.RuleImport.Files(layers, p => onDisk.TryGetValue(DataPath.Normalize(p), out var file) ? Path.GetFileName(Path.GetDirectoryName(file)) : null, new HashSet<string>())
                .Where(f => onDisk.ContainsKey(DataPath.Normalize(f.Path))),
        ];
    }

    /// <summary>Where a patcher's frameworks read rule files; null when it reads none a user could pick or is not open.</summary>
    public RuleFilePlaces? RuleFilePlaces(string patcher) =>
        Patchers.Sessions.FirstOrDefault(s => s.Patcher.Id == patcher).Session?.RuleFilePlaces;

    /// <summary>How many runtime layers to run for what a record list shows: up to the last that can change a name, or slots where the type has them.</summary>
    // slots need the layers up to the last that can change them, since a slot change can depend on what earlier layers did
    public int ListedLayers(bool slotted) =>
        Runtime.Layers.Select((l, i) => l.Info.Changes.Contains(typeof(SetName)) || l.Info.Changes.Contains(typeof(AddNameTag))
            || (slotted && (l.Info.Changes.Contains(typeof(AddBipedSlot)) || l.Info.Changes.Contains(typeof(RemoveBipedSlot)))) ? i + 1 : 0).DefaultIfEmpty().Max();

    /// <summary>Whether a runtime layer run for what a record list shows reads other records, so a change to any record may change what it shows of every one.</summary>
    public bool ListedLayersRead(bool slotted) => Runtime.Layers.Take(ListedLayers(slotted)).Any(l => l.Info.Reads is { Count: > 0 });

    // the frameworks opened again on the modlist without the files taken in, when there are any
    private RuntimeChain Chain()
    {
        var (patchers, _, modlist, quiet, working, recordsOf, edits) = _sources;
        var visible = Ignored.Count == 0 ? (IModlistContext)modlist : new HiddenFiles(modlist, Ignored);
        if (PluginsOnly)
        {
            return new RuntimeChain([], visible, modlist.ModOf, recordsOf, edits, working);
        }
        var layers = Ignored.Count == 0 ? Patchers.RuntimeLayers : PatcherSessions.Open(patchers, visible, quiet).WithLayersRead().RuntimeLayers;
        return new RuntimeChain([.. layers], visible, modlist.ModOf, recordsOf, edits, working);
    }

    // each layer's rules are listed only when someone reads the debug log
    private void LogOpened()
    {
        Log.For("Patchers").PatchersOpened(Patchers.Sessions.Count, Patchers.Failures.Count);
        var log = Log.For("RuntimeLayers");
        if (!log.IsEnabled(LogLevel.Debug))
        {
            return;
        }
        foreach (var layer in Runtime.Layers)
        {
            var problems = ProblemsOf(layer);
            log.LayerRead(layer.Info.Name, (Untrusted.Try(() => layer.Rules) ?? []).Count, problems.Count);
            foreach (var problem in problems)
            {
                log.LayerProblem(layer.Info.Name, problem);
            }
        }
    }

    private static IReadOnlyList<string> ProblemsOf(IRuntimeLayer layer) => Untrusted.Try(() => layer.Problems) ?? [];

    // Opened: the patchers as opened, their frameworks' files unread
    private sealed record Sources(
        IReadOnlyList<IPatcher> Patchers, PatcherSessions Opened, ModlistContext Modlist, IReadOnlySet<string>? Quiet, IProgress<RuntimeWork?>? Working,
        Func<string, IReadOnlyList<IRecordContext>> RecordsOf, Func<ILookup<FormKey, AppliedEdit>> Edits)
    {
        // a patcher whose files cannot be read fails only while they are read
        public PatcherSessions For(bool pluginsOnly) => pluginsOnly ? Opened : Opened.WithLayersRead();
    }
}
