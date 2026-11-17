// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>An open project over its modlist: actions with undo, the Edits they replay to, and export.</summary>
/// <remarks>Members are safe to call from any thread.</remarks>
public sealed class ProjectSession
{
    // where distribution and form-list targets usually are
    private static readonly string[] LikelyTargets = ["LeveledItem", "Container", "Outfit", "Npc", "FormList"];

    private readonly Lock _lock = new();
    private readonly Guid _modlistId;
    private readonly ActionHistory _history;
    private readonly Dictionary<FormKey, IRecordContext?> _contexts = [];

    /// <param name="data">The modlist's data.</param>
    /// <param name="project">The project as saved.</param>
    /// <param name="patchers">The installed patchers.</param>
    public ProjectSession(GameData data, Project project, IEnumerable<IPatcher> patchers)
    {
        _modlistId = project.ModlistId;
        Records = new RecordResolver(data, RecordKinds.For(data.Source.Release));
        Modlist = new ModlistContext(data, Records.Catalog(Kind("Keyword")));
        Patchers = PatcherSessions.Open(patchers, Modlist);
        Writers = [new EspWriter(data.Source.Release, data.LoadOrder, GameLanguage.Of(data.Source)), .. Patchers.Writers];
        _history = new ActionHistory(project.Actions);
        Replay = Refresh();
    }

    public RecordResolver Records { get; }

    public ModlistContext Modlist { get; }

    public PatcherSessions Patchers { get; }

    /// <summary>The built-in plugin writer, then those the patchers contribute.</summary>
    public IReadOnlyList<IWriter> Writers { get; }

    /// <summary>The project's Edits as the current actions produce them.</summary>
    public ReplayResult Replay { get; private set; }

    public Project Project
    {
        get
        {
            lock (_lock)
            {
                return new Project(_modlistId, [.. _history.Actions]);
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

    /// <summary>Records actions as one undo step.</summary>
    public ReplayResult Do(IReadOnlyList<ProjectAction> step) => Change(() => _history.Do(step));

    public ReplayResult Undo() => Change(_history.Undo);

    public ReplayResult Redo() => Change(_history.Redo);

    /// <summary>Contexts for records of one type, as Traits see them.</summary>
    public IReadOnlyList<IRecordContext> Contexts(RecordKind kind, IEnumerable<RecordSummary> records)
    {
        var summaries = records.ToList();
        var plugins = summaries.ToDictionary(s => s.FormKey, s => s.Plugin);
        var found = Records.Records(kind, summaries);
        lock (_lock)
        {
            foreach (var (key, record) in found)
            {
                _contexts[key] = Modlist.ContextOf(record, kind, plugins[key]);
            }
            return [.. found.Keys.Select(k => _contexts[k]!)];
        }
    }

    /// <summary>The record with the project's Edits, as the plugin writer would override it; null when nothing changes it.</summary>
    public IMajorRecordGetter? Edited(FormKey record)
    {
        var edits = Replay.Edits.Where(e => e.Edit.Target == record).Select(e => e.Edit).ToList();
        IRecordContext? context;
        lock (_lock)
        {
            context = _contexts.GetValueOrDefault(record);
        }
        return edits.Count == 0 || context is null ? null : EditPreview.Of(context, edits, Modlist);
    }

    public ExportPlan Plan(ExportPreset preset) => ExportPlan.Make(Replay.Edits, ExportPlan.WritersFor(preset, Writers), KnownRecords());

    /// <param name="preset">Which formats to write.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="name">Base name for the files written.</param>
    public ExportResult Export(ExportPreset preset, string outputDirectory, string name) =>
        Exporter.Export(Plan(preset), KnownRecords(), Modlist, outputDirectory, name);

    private RecordKind Kind(string name) => Records.Kinds.Single(k => k.Name == name);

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

    // resolves every record the actions and their Edits name, then replays
    private ReplayResult Refresh()
    {
        Resolve(_history.Actions.SelectMany(ActionTargets.Of));
        var replay = ProjectReplay.Replay(_history.Actions, Patchers, k => _contexts.GetValueOrDefault(k));
        Resolve(replay.Edits.Select(e => e.Edit.Target));
        return replay;
    }

    private void Resolve(IEnumerable<FormKey> records)
    {
        var missing = records.Where(k => !_contexts.ContainsKey(k)).ToHashSet();
        if (missing.Count == 0)
        {
            return;
        }
        var found = Records.Resolve(missing, Records.Kinds.Where(k => LikelyTargets.Contains(k.Name)));
        foreach (var key in missing)
        {
            _contexts[key] = found.TryGetValue(key, out var record) ? Modlist.ContextOf(record.Record, record.Kind, record.Plugin) : null;
        }
    }
}
