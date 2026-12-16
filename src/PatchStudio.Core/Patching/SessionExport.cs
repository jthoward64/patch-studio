// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>A session's exports: the writers, the one chosen for each kind of Edit, and the IDs keywords no plugin defines take.</summary>
/// <remarks>Members are safe to call from any thread.</remarks>
internal sealed class SessionExport
{
    private readonly Lock _lock = new();
    private IdRegistry _ids;
    private readonly ModlistContext _modlist;
    private readonly SessionRecords _records;
    private readonly Func<SessionState> _state;
    private readonly EspWriter _plugin;
    private readonly GameRelease _release;

    /// <param name="data">The modlist's data.</param>
    /// <param name="resolver">Finds the load order's records.</param>
    /// <param name="project">The project as saved, with where its own forms stand in its plugins.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="records">The session's records.</param>
    /// <param name="state">The project's Edits and patchers now.</param>
    public SessionExport(
        GameData data, RecordResolver resolver, Project project, ModlistContext modlist, SessionRecords records, Func<SessionState> state)
    {
        (_modlist, _records, _state) = (modlist, records, state);
        _ids = project.Ids;
        var addons = resolver.Kind("ArmorAddon");
        _release = data.Source.Release;
        _plugin = new EspWriter(_release, data.LoadOrder, data.Language, keys => resolver.Resolve(keys, [addons]), new Modlists.Reading.PluginReader(data).Open,
            new PluginIds(() => Ids, () => _state().Project.LowerRange, Release), project: () => _state().Project.Id,
            stored: (record, field) => Carrier(_state(), record, field));
        OneLayout = BuiltIn(_plugin);
    }

    /// <summary>The built-in plugin writer, then those the patchers contribute.</summary>
    public IReadOnlyList<IWriter> Writers => WritersOf(_state().Frameworks.Patchers, PluginLayout.One);

    private IReadOnlyList<IWriter> OneLayout { get; }

    private IReadOnlyList<IWriter> BuiltIn(EspWriter plugin) => [plugin, new SpriggitWriter(plugin, _release, SpriggitCli.Find)];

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

    public ExportPlan Plan(ExportFormat format) => Plan(format, _state(), PluginLayout.One);

    /// <summary>What a plugin export in the format would need of its plugins; null when the Plugin target writes nothing.</summary>
    public PluginShape? PluginShape(ExportFormat format)
    {
        var edits = Plan(format).Assignments.Where(a => IsPlugin(a.Writer)).SelectMany(a => a.Edits).Select(e => e.Edit).ToList();
        return edits.Count == 0 ? null : _plugin.Shape(new WriteRequest(edits, _records.KnownRecords(), _modlist, "", "Shape"));
    }

    /// <summary>Writes each target in use to a file under its output name.</summary>
    /// <param name="format">How the Plugin target is written.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="layout">How the Plugin target lays its records out; null for one full plugin.</param>
    public ExportResult Export(ExportFormat format, string outputDirectory, PluginLayout? layout = null)
    {
        var state = _state();
        return Exporter.Export(
            Plan(format, state, layout ?? PluginLayout.One), _records.KnownRecords(), _modlist, outputDirectory, w => state.Project.OutputName(IsPlugin(w) ? EspWriter.Id : w.Info.Id));
    }

    // each target's layers written by its writer alone, the Plugin target's as the format and layout say
    private ExportPlan Plan(ExportFormat format, SessionState state, PluginLayout layout)
    {
        var edits = state.Replay.ByLayer;
        var writers = WritersOf(state.Frameworks.Patchers, layout);
        IWriter? WriterOf(string target) =>
            writers.FirstOrDefault(w => w.Info.Id == (target == EspWriter.Id && format == ExportFormat.Spriggit ? SpriggitWriter.Id : target));
        var targets = state.Project.Enabled.GroupBy(l => l.Target).Select(t => (WriterOf(t.Key), (IReadOnlyList<AppliedEdit>)[.. t.SelectMany(l => edits[l.Id])]));
        return RuleExports.Lift(ExportPlan.For(targets, _records.KnownRecords()), state.Replay.Matched, _records.Of, _modlist);
    }

    // the record as the last layer carrying the field onto it stores it
    private static IMajorRecordGetter? Carrier(SessionState state, FormKey record, string field) =>
        state.Replay.AllOn[record].LastOrDefault(e => e.Edit.Change is CarryField carry && carry.Field == field)?.Origin.Own()?.Layer is { } layer
            ? state.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Carried.FirstOrDefault(r => r.FormKey == record)
            : null;

    private static bool IsPlugin(IWriter writer) => writer.Info.Id is EspWriter.Id or SpriggitWriter.Id;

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
