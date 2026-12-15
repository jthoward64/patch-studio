// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>A session's exports: the writers, the one chosen for each kind of Edit, and the IDs keywords no plugin defines take.</summary>
/// <remarks>Members are safe to call from any thread.</remarks>
internal sealed class SessionExport
{
    // the default format for a kind of Edit several can write
    private static readonly string[] PreferredConfigWriters = ["kid", "spid", "flm", "robco", "skypatcher", "okt"];

    private readonly Lock _lock = new();
    private readonly Dictionary<EditType, string> _formats;
    private IdRegistry _ids;
    private readonly ModlistContext _modlist;
    private readonly SessionRecords _records;
    private readonly IReadOnlyList<IPatcher> _installed;
    private readonly Func<SessionState> _state;
    private readonly EspWriter _plugin;
    private readonly GameRelease _release;

    /// <param name="data">The modlist's data.</param>
    /// <param name="resolver">Finds the load order's records.</param>
    /// <param name="project">The project as saved, with where its own forms stand in its plugins.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="records">The session's records.</param>
    /// <param name="installed">The installed patchers, opened again over an export to find what runtime frameworks change back.</param>
    /// <param name="state">The project's Edits and patchers now.</param>
    public SessionExport(
        GameData data, RecordResolver resolver, Project project, ModlistContext modlist, SessionRecords records, IReadOnlyList<IPatcher> installed,
        Func<SessionState> state)
    {
        (_modlist, _records, _installed, _state) = (modlist, records, installed, state);
        _formats = [];
        _ids = project.Ids;
        var addons = resolver.Kind("ArmorAddon");
        _release = data.Source.Release;
        _plugin = new EspWriter(_release, data.LoadOrder, data.Language, keys => resolver.Resolve(keys, [addons]), new Modlists.Reading.PluginReader(data).Open,
            new PluginIds(() => Ids, () => _state().Project.LowerRange, Release));
        OneLayout = BuiltIn(_plugin);
    }

    /// <summary>The built-in plugin writer, then those the patchers contribute.</summary>
    public IReadOnlyList<IWriter> Writers => WritersOf(_state().Frameworks.Patchers, PluginLayout.One);

    private IReadOnlyList<IWriter> OneLayout { get; }

    private IReadOnlyList<IWriter> BuiltIn(EspWriter plugin) => [plugin, new SpriggitWriter(plugin, _release, SpriggitCli.Find)];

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

    /// <summary>Where the project's own forms stand in its plugins, as exports so far gave them.</summary>
    public IdRegistry Ids
    {
        get
        {
            lock (_lock)
            {
                return _ids;
            }
        }
    }

    /// <summary>Takes back the places of forms the project no longer has, so new forms may take them.</summary>
    /// <param name="records">The local IDs of the records the project creates.</param>
    /// <param name="keywords">The editor IDs of the keywords the project gives that no plugin defines.</param>
    public void Reclaim(IReadOnlySet<uint> records, IReadOnlySet<string> keywords)
    {
        lock (_lock)
        {
            _ids = _ids.Reclaimed(records, keywords);
        }
    }

    /// <summary>The writers an export in the format writes with, most preferred first.</summary>
    public IReadOnlyList<IWriter> WritersFor(ExportFormat format) => WritersFor(format, _state().Frameworks.Patchers, PluginLayout.One);

    private IReadOnlyList<IWriter> WritersFor(ExportFormat format, PatcherSessions patchers, PluginLayout layout) => format switch
    {
        ExportFormat.Plugin => [WritersOf(patchers, layout).First(w => w.Info.Id == EspWriter.Id)],
        ExportFormat.Spriggit => [WritersOf(patchers, layout).First(w => w.Info.Id == SpriggitWriter.Id)],
        ExportFormat.PatcherConfig => [.. patchers.Writers.OrderBy(w => Array.IndexOf(PreferredConfigWriters, w.Info.Id) is var i and >= 0 ? i : int.MaxValue)],
        _ => throw new System.Diagnostics.UnreachableException(),
    };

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

    public ExportPlan Plan(ExportFormat format) => Plan(format, _state(), PluginLayout.One);

    /// <summary>What a plugin export in the format would need of its plugins; null for a format that writes none.</summary>
    public PluginShape? PluginShape(ExportFormat format)
    {
        if (format == ExportFormat.PatcherConfig)
        {
            return null;
        }
        var plan = Plan(format);
        var edits = plan.Assignments.SelectMany(a => a.Edits).Select(e => e.Edit).ToList();
        return edits.Count == 0 ? null : _plugin.Shape(new WriteRequest(edits, _records.KnownRecords(), _modlist, "", "Shape"));
    }

    /// <summary>What an export would change that runtime frameworks change back in game.</summary>
    /// <param name="format">What to write.</param>
    /// <param name="name">Base name for the plugin, as the export will use it.</param>
    /// <param name="loadLast">As <see cref="Exporter.Export"/> takes it.</param>
    /// <param name="layout">How a plugin export lays its records out; null for one full plugin.</param>
    public IReadOnlyList<RuntimeConflict> RuntimeConflicts(ExportFormat format, string name, bool loadLast = false, PluginLayout? layout = null)
    {
        var state = _state();
        var plan = Plan(format, state, layout ?? PluginLayout.One);
        return Core.Export.RuntimeConflicts.Find(
            plan, folder => Export(plan, format, folder, name, loadLast, state), _records.KnownRecords(), _modlist, _modlist.ModOf, _installed, _records.Of);
    }

    /// <param name="format">What to write.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="name">Base name for the plugin.</param>
    /// <param name="loadLast">As <see cref="Exporter.Export"/> takes it.</param>
    /// <param name="layout">How a plugin export lays its records out; null for one full plugin.</param>
    public ExportResult Export(ExportFormat format, string outputDirectory, string name, bool loadLast = false, PluginLayout? layout = null)
    {
        var state = _state();
        return Export(Plan(format, state, layout ?? PluginLayout.One), format, outputDirectory, name, loadLast, state);
    }

    private ExportResult Export(ExportPlan plan, ExportFormat format, string outputDirectory, string name, bool loadLast, SessionState state) =>
        Exporter.Export(plan, _records.KnownRecords(), _modlist, outputDirectory, name, format == ExportFormat.PatcherConfig ? state.Frameworks.Patchers.GroupOf : null, loadLast);

    private ExportPlan Plan(ExportFormat format, SessionState state, PluginLayout layout) =>
        RuleExports.Lift(
            ExportPlan.Make(
                [.. state.Replay.All], WritersFor(format, state.Frameworks.Patchers, layout), _records.KnownRecords(),
                format == ExportFormat.PatcherConfig ? Formats : null),
            state.Replay.Matched, _records.Of, _modlist);

    private IReadOnlyList<IWriter> WritersOf(PatcherSessions patchers, PluginLayout layout) =>
        [.. layout == PluginLayout.One ? OneLayout : BuiltIn(_plugin.Laid(layout)), .. patchers.Writers];

    private void Release(IdRegistry released)
    {
        lock (_lock)
        {
            _ids = _ids.With(released.Records, released.Keywords);
        }
    }
}
