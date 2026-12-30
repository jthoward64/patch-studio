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
    private readonly Func<RulesLayer, LayerFiles> _filesOf;
    private readonly EspWriter _plugin;
    private readonly GameRelease _release;
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<RulesLayer, Dictionary<FormKey, IMajorRecordGetter>> _carried = [];
    // each state's plans by layout, worked out once while the state is current
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<SessionState, System.Collections.Concurrent.ConcurrentDictionary<PluginLayout, Lazy<ExportPlan>>> _plans = [];

    /// <param name="data">The modlist's data.</param>
    /// <param name="resolver">Finds the load order's records.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="records">The session's records.</param>
    /// <param name="state">The project's Edits and patchers now.</param>
    /// <param name="filesOf">The files besides records a layer gives.</param>
    public SessionExport(
        GameData data, RecordResolver resolver, ModlistContext modlist, SessionRecords records, Func<SessionState> state, Func<RulesLayer, LayerFiles> filesOf)
    {
        (_modlist, _records, _state, _filesOf) = (modlist, records, state, filesOf);
        var addons = resolver.Kind("ArmorAddon");
        _release = data.Source.Release;
        _plugin = new EspWriter(_release, data.LoadOrder, data.Language, keys => resolver.Resolve(keys, [addons]), new Modlists.Reading.PluginReader(data).Open,
            new PluginIds(() => _state().Project.Ids, () => _state().Project.LowerRange), project: () => _state().Project.Id,
            stored: Carrier);
        OneLayout = [_plugin];
    }

    /// <summary>The built-in plugin writer, then those the patchers contribute.</summary>
    public IReadOnlyList<IWriter> Writers => WritersIn(_state());

    /// <summary>The writers as the session's state has them.</summary>
    internal IReadOnlyList<IWriter> WritersIn(SessionState state) => WritersOf(state.Frameworks.Patchers, PluginLayout.One);

    private IReadOnlyList<IWriter> OneLayout { get; }

    public ExportPlan Plan() => Plan(_state(), PluginLayout.One);

    /// <summary>What a plugin export would need of its plugins; null when the Plugin target writes nothing.</summary>
    public PluginShape? PluginShape()
    {
        // one with no Edits still writes the records the project creates
        var plugin = Plan().Assignments.Where(a => a.Writer.Info.Id == EspWriter.Id).ToList();
        return plugin.Count == 0 ? null : _plugin.Shape(new WriteRequest([.. plugin.SelectMany(a => a.Edits).Select(e => e.Edit)], _records.KnownNow(), _modlist, new MemoryFiles(), "Shape"));
    }

    /// <summary>Writes each target in use to a file under its output name, and the files enabled generated layers hold, a later layer's over an earlier
    /// one's; the places it gives forms are not kept.</summary>
    /// <param name="format">How the Plugin target is written.</param>
    /// <param name="output">Where the files go.</param>
    /// <param name="layout">How the Plugin target lays its records out; null for one full plugin.</param>
    public ExportResult Export(ExportFormat format, OutputFiles output, PluginLayout? layout = null)
    {
        var state = _state();
        var written = new MemoryFiles();
        var result = Exporter.Export(Plan(state, layout ?? PluginLayout.One), _records.KnownNow(), _modlist, written, w => state.Project.OutputName(w.Info.Id));
        if (format == ExportFormat.Spriggit)
        {
            result = SpriggitText.Convert(result, written, _release);
        }
        foreach (var (path, bytes) in written.Files)
        {
            output.Write(path, bytes);
        }
        List<string> held = [.. state.Project.Enabled(state.Frameworks.Order).SelectMany(l => output.Add(_filesOf(l)))];
        return held.Count == 0 ? result : result with { Files = [.. result.Files, .. held.Distinct(StringComparer.OrdinalIgnoreCase).Except(result.Files, StringComparer.OrdinalIgnoreCase)] };
    }

    /// <summary>The Edits written in memory as one plugin under <see cref="ProjectRecords.Plugin"/>, the project's own records among them at their own
    /// FormKeys, those named in <paramref name="created"/> alone.</summary>
    public PluginBelow PluginOf(IReadOnlyList<Edit> edits, IReadOnlySet<FormKey> created)
    {
        var records = _records.KnownRecords().Where(r => r.Key.ModKey != ProjectRecords.Plugin || created.Contains(r.Key)).ToDictionary();
        return _plugin.InMemory(new WriteRequest(edits, records, _modlist, new MemoryFiles(), ""));
    }

    // each target's layers written by its writer alone, the Plugin target's as the layout says
    private ExportPlan Plan(SessionState state, PluginLayout layout) =>
        _plans.GetValue(state, static _ => []).GetOrAdd(layout, k => new(() => Planned(state, k), LazyThreadSafetyMode.PublicationOnly)).Value;

    private ExportPlan Planned(SessionState state, PluginLayout layout)
    {
        var edits = state.Replay.ByLayer;
        var writers = WritersOf(state.Frameworks.Patchers, layout);
        IWriter? WriterOf(string target) => writers.FirstOrDefault(w => w.Info.Id == target);
        var targets = state.Project.Enabled(state.Frameworks.Order).GroupBy(l => l.Target).Select(t => (WriterOf(t.Key), (IReadOnlyList<AppliedEdit>)[.. t.SelectMany(l => edits[l.Id])]));
        return RuleExports.Lift(ExportPlan.For(targets, _records.KnownRecords()), state.Replay.Matched, _records.Of, _modlist);
    }

    /// <summary>The record as the layer carrying that value of the field onto it stores it; null when none does.</summary>
    public IMajorRecordGetter? Carrier(FormKey record, CarryField carry) => Carrier(_state(), record, carry);

    private IMajorRecordGetter? Carrier(SessionState state, FormKey record, CarryField carry) =>
        state.Replay.AllOn[record].LastOrDefault(e => carry.Equals(e.Edit.Change))?.Origin.Own()?.Layer is { } layer
            && state.Project.Layers.FirstOrDefault(l => l.Id == layer) is { } held
                ? _carried.GetValue(held, static l => l.Carried.DistinctBy(r => r.FormKey).ToDictionary(r => r.FormKey)).GetValueOrDefault(record)
                : null;

    private IReadOnlyList<IWriter> WritersOf(PatcherSessions patchers, PluginLayout layout) =>
        [.. layout == PluginLayout.One ? OneLayout : [_plugin.Laid(layout)], .. patchers.Writers];
}
