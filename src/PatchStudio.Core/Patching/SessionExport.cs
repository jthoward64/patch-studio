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

/// <summary>A session's exports: the writers, and the one chosen for each kind of Edit.</summary>
/// <remarks>Members are safe to call from any thread.</remarks>
internal sealed class SessionExport
{
    private readonly ModlistContext _modlist;
    private readonly SessionRecords _records;
    private readonly Func<SessionState> _state;
    private readonly EspWriter _plugin;
    private readonly GameRelease _release;
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<RulesLayer, Dictionary<FormKey, IMajorRecordGetter>> _carried = [];
    // each state's plans by format and layout, worked out once while the state is current
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<SessionState, System.Collections.Concurrent.ConcurrentDictionary<(ExportFormat, PluginLayout), Lazy<ExportPlan>>> _plans = [];

    /// <param name="data">The modlist's data.</param>
    /// <param name="resolver">Finds the load order's records.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="records">The session's records.</param>
    /// <param name="state">The project's Edits and patchers now.</param>
    public SessionExport(
        GameData data, RecordResolver resolver, ModlistContext modlist, SessionRecords records, Func<SessionState> state)
    {
        (_modlist, _records, _state) = (modlist, records, state);
        var addons = resolver.Kind("ArmorAddon");
        _release = data.Source.Release;
        _plugin = new EspWriter(_release, data.LoadOrder, data.Language, keys => resolver.Resolve(keys, [addons]), new Modlists.Reading.PluginReader(data).Open,
            new PluginIds(() => _state().Project.Ids, () => _state().Project.LowerRange), project: () => _state().Project.Id,
            stored: (record, field) => Carrier(_state(), record, field));
        OneLayout = BuiltIn(_plugin);
    }

    /// <summary>The built-in plugin writer, then those the patchers contribute.</summary>
    public IReadOnlyList<IWriter> Writers => WritersOf(_state().Frameworks.Patchers, PluginLayout.One);

    private IReadOnlyList<IWriter> OneLayout { get; }

    private IReadOnlyList<IWriter> BuiltIn(EspWriter plugin) => [plugin, new SpriggitWriter(plugin, _release, SpriggitCli.Find)];

    public ExportPlan Plan(ExportFormat format) => Plan(format, _state(), PluginLayout.One);

    /// <summary>What a plugin export in the format would need of its plugins; null when the Plugin target writes nothing.</summary>
    public PluginShape? PluginShape(ExportFormat format)
    {
        var edits = Plan(format).Assignments.Where(a => IsPlugin(a.Writer)).SelectMany(a => a.Edits).Select(e => e.Edit).ToList();
        return edits.Count == 0 ? null : _plugin.Shape(new WriteRequest(edits, _records.KnownRecords(), _modlist, "", "Shape"));
    }

    /// <summary>Writes each target in use to a file under its output name, and the files enabled generated layers hold, a later layer's over an earlier
    /// one's; the places it gives forms are not kept.</summary>
    /// <param name="format">How the Plugin target is written.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="layout">How the Plugin target lays its records out; null for one full plugin.</param>
    public ExportResult Export(ExportFormat format, string outputDirectory, PluginLayout? layout = null)
    {
        var state = _state();
        var result = Exporter.Export(
            Plan(format, state, layout ?? PluginLayout.One), _records.KnownRecords(), _modlist, outputDirectory, w => state.Project.OutputName(IsPlugin(w) ? EspWriter.Id : w.Info.Id));
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var (path, bytes) in state.Project.Enabled(state.Frameworks.Order).SelectMany(l => l.Files))
        {
            files[path] = bytes;
        }
        return files.Count == 0 ? result : result with { Files = [.. result.Files, .. LayerFiles.Write(files, outputDirectory).Except(result.Files, StringComparer.OrdinalIgnoreCase)] };
    }

    /// <summary>The Edits written in memory as one plugin under <see cref="ProjectRecords.Plugin"/>, the project's own records among them at their own
    /// FormKeys, those named in <paramref name="created"/> alone.</summary>
    public PluginBelow PluginOf(IReadOnlyList<Edit> edits, IReadOnlySet<FormKey> created)
    {
        var records = _records.KnownRecords().Where(r => r.Key.ModKey != ProjectRecords.Plugin || created.Contains(r.Key)).ToDictionary();
        return _plugin.InMemory(new WriteRequest(edits, records, _modlist, "", ""));
    }

    // each target's layers written by its writer alone, the Plugin target's as the format and layout say
    private ExportPlan Plan(ExportFormat format, SessionState state, PluginLayout layout) =>
        _plans.GetValue(state, static _ => []).GetOrAdd((format, layout), k => new(() => Planned(k.Item1, state, k.Item2), LazyThreadSafetyMode.PublicationOnly)).Value;

    private ExportPlan Planned(ExportFormat format, SessionState state, PluginLayout layout)
    {
        var edits = state.Replay.ByLayer;
        var writers = WritersOf(state.Frameworks.Patchers, layout);
        IWriter? WriterOf(string target) =>
            writers.FirstOrDefault(w => w.Info.Id == (target == EspWriter.Id && format == ExportFormat.Spriggit ? SpriggitWriter.Id : target));
        var targets = state.Project.Enabled(state.Frameworks.Order).GroupBy(l => l.Target).Select(t => (WriterOf(t.Key), (IReadOnlyList<AppliedEdit>)[.. t.SelectMany(l => edits[l.Id])]));
        return RuleExports.Lift(ExportPlan.For(targets, _records.KnownRecords()), state.Replay.Matched, _records.Of, _modlist);
    }

    // the record as the last layer carrying the field onto it stores it
    private IMajorRecordGetter? Carrier(SessionState state, FormKey record, string field) =>
        state.Replay.AllOn[record].LastOrDefault(e => e.Edit.Change is CarryField carry && carry.Field == field)?.Origin.Own()?.Layer is { } layer
            && state.Project.Layers.FirstOrDefault(l => l.Id == layer) is { } held
                ? _carried.GetValue(held, static l => l.Carried.DistinctBy(r => r.FormKey).ToDictionary(r => r.FormKey)).GetValueOrDefault(record)
                : null;

    private static bool IsPlugin(IWriter writer) => writer.Info.Id is EspWriter.Id or SpriggitWriter.Id;

    private IReadOnlyList<IWriter> WritersOf(PatcherSessions patchers, PluginLayout layout) =>
        [.. layout == PluginLayout.One ? OneLayout : BuiltIn(_plugin.Laid(layout)), .. patchers.Writers];
}
