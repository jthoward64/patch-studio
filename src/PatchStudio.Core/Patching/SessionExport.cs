// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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
    private readonly Dictionary<string, uint> _keywordIds;
    private readonly ModlistContext _modlist;
    private readonly SessionRecords _records;
    private readonly IReadOnlyList<IPatcher> _installed;
    private readonly Func<ReplayResult> _replay;
    private readonly Func<PatcherSessions> _patchers;

    /// <param name="data">The modlist's data.</param>
    /// <param name="resolver">Finds the load order's records.</param>
    /// <param name="project">The project as saved, with its formats and keyword IDs.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="records">The session's records.</param>
    /// <param name="installed">The installed patchers, opened again over an export to find what runtime frameworks change back.</param>
    /// <param name="replay">The project's Edits now.</param>
    /// <param name="patchers">The patchers opened now.</param>
    public SessionExport(
        GameData data, RecordResolver resolver, Project project, ModlistContext modlist, SessionRecords records, IReadOnlyList<IPatcher> installed,
        Func<ReplayResult> replay, Func<PatcherSessions> patchers)
    {
        (_modlist, _records, _installed, _replay, _patchers) = (modlist, records, installed, replay, patchers);
        _formats = [with(project.Formats)];
        _keywordIds = new Dictionary<string, uint>(project.KeywordIds, StringComparer.OrdinalIgnoreCase);
        var addons = resolver.Kind("ArmorAddon");
        var plugin = new EspWriter(data.Source.Release, data.LoadOrder, data.Language, keys => resolver.Resolve(keys, [addons]), new Modlists.Reading.PluginReader(data).Open, KeywordId);
        BuiltIn = [plugin, new SpriggitWriter(plugin, data.Source.Release, SpriggitCli.Find)];
    }

    /// <summary>The built-in plugin writer, then those the patchers contribute.</summary>
    public IReadOnlyList<IWriter> Writers => [.. BuiltIn, .. _patchers().Writers];

    private IReadOnlyList<IWriter> BuiltIn { get; }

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

    /// <summary>The ID each keyword no plugin defines has taken in a plugin export, by editor ID.</summary>
    public IReadOnlyDictionary<string, uint> KeywordIds
    {
        get
        {
            lock (_lock)
            {
                return new Dictionary<string, uint>(_keywordIds, StringComparer.OrdinalIgnoreCase);
            }
        }
    }

    /// <summary>The writers an export in the format writes with, most preferred first.</summary>
    public IReadOnlyList<IWriter> WritersFor(ExportFormat format) => format switch
    {
        ExportFormat.Plugin => [Writers.First(w => w.Info.Id == EspWriter.Id)],
        ExportFormat.Spriggit => [Writers.First(w => w.Info.Id == SpriggitWriter.Id)],
        ExportFormat.PatcherConfig => [.. _patchers().Writers.OrderBy(w => Array.IndexOf(PreferredConfigWriters, w.Info.Id) is var i and >= 0 ? i : int.MaxValue)],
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

    public ExportPlan Plan(ExportFormat format) =>
        RuleExports.Lift(
            ExportPlan.Make(_replay().Edits, WritersFor(format), _records.KnownRecords(), format == ExportFormat.PatcherConfig ? Formats : null), _replay().Matched, _records.Of, _modlist);

    /// <summary>What an export would change that runtime frameworks change back in game.</summary>
    /// <param name="format">What to write.</param>
    /// <param name="name">Base name for the plugin, as the export will use it.</param>
    public IReadOnlyList<RuntimeConflict> RuntimeConflicts(ExportFormat format, string name) =>
        Core.Export.RuntimeConflicts.Find(Plan(format), folder => Export(format, folder, name), _records.KnownRecords(), _modlist, _modlist.ModOf, _installed, _records.Of);

    /// <param name="format">What to write.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="name">Base name for the plugin.</param>
    public ExportResult Export(ExportFormat format, string outputDirectory, string name) =>
        Exporter.Export(Plan(format), _records.KnownRecords(), _modlist, outputDirectory, name, format == ExportFormat.PatcherConfig ? _patchers().GroupOf : null);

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
}
