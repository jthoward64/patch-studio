// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Archives;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist as patchers see it.</summary>
public sealed class ModlistContext : IModlistContext
{
    private readonly HashSet<ModKey> _active;
    private readonly Dictionary<string, ModKey> _byFileName;
    private readonly Dictionary<string, FormKey> _keywords;
    private readonly Dictionary<FormKey, string> _keywordIds;
    private readonly Dictionary<FormKey, string> _keywordTypes;
    private readonly Lazy<IMeshShape?> _meshShape;
    private readonly Func<string, IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>?>? _keywordsUsedOn;
    private readonly EffectKeywords? _effects;
    private readonly Func<FormKey, string, bool?>? _isRecordType;
    private readonly Func<string, IReadOnlyList<FormKey>>? _formsNamed;
    private readonly Func<FormKey, string, IRecordContext?>? _record;
    private readonly Func<string, RecordLink, IReadOnlySet<FormKey>?>? _linkValues;
    private readonly Func<string, IReadOnlyList<FormKey>?>? _formsOf;
    private readonly Func<FormKey, ReferencePlacement?>? _placement;
    private readonly Func<FormKey, int?>? _timesPlaced;
    private readonly Func<FormKey, int?>? _questsPointingAt;
    private readonly Lazy<IReadOnlyList<UnresolvedLink>>? _unresolvedLinks;
    private readonly Func<IEnumerable<IRuntimeLayer>>? _runtimeLayers;
    private readonly Func<IReadOnlyList<OutsideRun>>? _outsideRuns;
    private readonly Lazy<PluginRecordWalk> _walk;
    private readonly Lazy<IReadOnlyList<DeletedNavmesh>> _deletedNavmeshes;
    private readonly Lazy<Version?> _gameVersion;
    private readonly Lazy<Version?> _extenderVersion;
    private readonly Lazy<IReadOnlyList<IdenticalRecord>> _sameAsOrigin;
    private readonly Lazy<IReadOnlyList<IdenticalRecord>> _sameAsMaster;
    private readonly Lazy<IReadOnlyList<MergedList>> _merged;
    private readonly Lazy<IReadOnlyList<RegressedRecord>> _regressed;
    private readonly Lazy<IReadOnlyList<PrevisFault>> _previs;
    private readonly Lazy<FaceGenReading> _faceGen;
    private readonly Lazy<VoiceReading> _voiceLines;
    private readonly Lazy<BodySlideBuilds?> _bodySlideBuilds;
    private readonly Lazy<IReadOnlyList<AssetFault>> _assetFaults;

    private readonly Lazy<EditScriptsFolder?> _editScripts;

    /// <param name="data">The modlist's data.</param>
    /// <param name="keywords">Every keyword record in the load order.</param>
    /// <param name="meshShape">What of the body armor covers, made once a patcher first asks.</param>
    /// <param name="keywordsUsedOn">The keywords each record type's winning records use, with their plugins; null for a type that cannot be read.</param>
    /// <param name="effects">Follows records to the effects they carry; null to leave them unknown.</param>
    /// <param name="isRecordType">Whether a form is a record of a type; null to leave it unknown.</param>
    /// <param name="formsNamed">The forms carrying an editor ID, in the order the game meets them; null to find none.</param>
    /// <param name="record">A record of a type as the load order leaves it; null to find none.</param>
    /// <param name="linkValues">The forms a link holds across the load order's records of a type.</param>
    /// <param name="placement">Where a placed reference is; null to find none.</param>
    /// <param name="formsOf">The load order's winning records of a type.</param>
    /// <param name="offersMissing">Whether patchers offer Traits for mods the load order lacks.</param>
    /// <param name="timesPlaced">How many references place a base object; null to leave it unknown.</param>
    /// <param name="questsPointingAt">How many quests point at a record; null to leave it unknown.</param>
    /// <param name="runtimeLayers">The patchers' runtime layers as they stand when asked; null for none.</param>
    /// <param name="outsideRuns">What programs run outside PatchStudio last ran with, read when asked; null for none.</param>
    /// <param name="recordKinds">The record types, listed and placed, that name records in what it reports; none to name them by Mutagen's own names.</param>
    /// <param name="unresolvedLinks">The winning records' links to forms no active plugin gives, found once when first asked; null to find none.</param>
    /// <param name="fieldNames">The words for a record field, by Mutagen's name for it; null leaves the name.</param>
    /// <param name="bodySlideBuilds">BodySlide's outfits as built into the modlist outside any project, read once when first asked; null reads none.</param>
    /// <param name="references">The load order's placed references, asked for when first needed; null reads them from the plugins.</param>
    /// <param name="deletedNavmeshes">The navmeshes among the records plugins delete that stay deleted, found once when first asked; null to find none.</param>
    public ModlistContext(
        GameData data, RecordCatalog keywords, Func<IMeshShape?>? meshShape = null, Func<string, IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>?>? keywordsUsedOn = null,
        EffectKeywords? effects = null, Func<FormKey, string, bool?>? isRecordType = null, Func<string, IReadOnlyList<FormKey>>? formsNamed = null,
        Func<FormKey, string, IRecordContext?>? record = null, Func<string, RecordLink, IReadOnlySet<FormKey>?>? linkValues = null,
        Func<FormKey, ReferencePlacement?>? placement = null, Func<string, IReadOnlyList<FormKey>?>? formsOf = null, bool offersMissing = false,
        Func<FormKey, int?>? timesPlaced = null, Func<FormKey, int?>? questsPointingAt = null, Func<IReadOnlyList<UnresolvedLink>>? unresolvedLinks = null,
        IReadOnlyList<RecordKind>? recordKinds = null, Func<IEnumerable<IRuntimeLayer>>? runtimeLayers = null,
        Func<IReadOnlyList<OutsideRun>>? outsideRuns = null, Func<string, string>? fieldNames = null, Func<BodySlideBuilds>? bodySlideBuilds = null,
        Func<ReferenceIndex>? references = null, Func<IReadOnlyList<DeletedRecord>, IReadOnlyList<DeletedNavmesh>>? deletedNavmeshes = null)
    {
        _unresolvedLinks = unresolvedLinks is null ? null : new(unresolvedLinks);
        _runtimeLayers = runtimeLayers;
        _outsideRuns = outsideRuns;
        _walk = new(() => PluginRecordWalk.Of(data, recordKinds ?? []));
        _deletedNavmeshes = new(() => deletedNavmeshes?.Invoke(_walk.Value.Deleted) ?? []);
        _gameVersion = new(() => GameExecutable.Version(data.Source));
        _extenderVersion = new(() => GameExecutable.ExtenderVersion(data.Source));
        _sameAsOrigin = new(() => Records.IdenticalRecords.Of(data, recordKinds ?? [], full: false));
        _sameAsMaster = new(() => Records.IdenticalRecords.Of(data, recordKinds ?? [], full: true));
        _merged = new(() => [.. Records.Merges.MergeScan.Of(data).Select(m => new MergedList(m.Record, m.Kind.RecordType, m.Winner, m.Added, m.Removed))]);
        _regressed = new(() =>
        [
            .. Records.Regressions.RegressionScan.Of(data)
                .Select(r => r with { Fields = [.. r.Fields.Where(f => f.Reported)] })
                .Where(r => r.Fields.Count > 0)
                .Select(r => new RegressedRecord(r.Record, r.Kind.RecordType, r.Winner, [.. r.Fields.Select(f => new RegressedField(
                    f.Field.Name, fieldNames?.Invoke(f.Field.Name) ?? f.Field.Name, f.Setter, f.Tagged, f.Field.Value(r.Won), f.Field.Value(f.Source)))])),
        ]);
        _previs = new(() => Records.Previs.PrevisScan.Of(data));
        _assetFaults = new(() => Assets.AssetScan.Of(data));
        _faceGen = new(() => NpcAppearance.FaceGenScan.Of(data));
        _voiceLines = new(() => Voice.VoiceScan.Of(data, references ?? (() => ReferenceIndex.Build(data))));
        _bodySlideBuilds = new(() => bodySlideBuilds?.Invoke());
        (_timesPlaced, _questsPointingAt) = (timesPlaced, questsPointingAt);
        OffersMissing = offersMissing;
        _formsOf = formsOf;
        _formsNamed = formsNamed;
        _record = record;
        _effects = effects;
        _isRecordType = isRecordType;
        _linkValues = linkValues;
        _placement = placement;
        Data = data;
        _editScripts = new(() => data.Source.EditScripts is { } root ? new EditScriptsFolder(root) : null);
        _keywordsUsedOn = keywordsUsedOn;
        _meshShape = new Lazy<IMeshShape?>(meshShape ?? (() => null));
        LoadOrder = [.. data.LoadOrder.Active.Select(p => p.ModKey)];
        Language = GameLanguage.Name(data.Source);
        _active = [.. LoadOrder];
        _byFileName = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var plugin in LoadOrder)
        {
            _byFileName.TryAdd(plugin.FileName.String, plugin);
        }
        _keywords = [with(StringComparer.OrdinalIgnoreCase)];
        _keywordIds = [];
        _keywordTypes = keywords.Records.Where(k => k.Type is not null).ToDictionary(k => k.FormKey, k => k.Type!);
        foreach (var keyword in keywords.Records.Where(k => k.EditorId is not null))
        {
            _keywords[keyword.EditorId!] = keyword.FormKey;
            _keywordIds[keyword.FormKey] = keyword.EditorId!;
        }
    }

    public GameRelease Release => Data.Source.Release;

    public IMeshShape? MeshShape => _meshShape.Value;

    public float? MeshFloat(string mesh, string name)
    {
        try
        {
            return Assets.NifCache.Use(this, mesh, file => Assets.MeshFloats.Below(file, name));
        }
        catch (ProblemException e) when (e.Problem is Assets.UnreadableFile)
        {
            return null;
        }
    }

    public bool OffersMissing { get; }

    public IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType) => _keywordsUsedOn?.Invoke(recordType);

    public bool? IsRecordType(FormKey form, string recordType) => _isRecordType?.Invoke(form, recordType);

    public IReadOnlyList<FormKey> FormsNamed(string editorId) => _formsNamed?.Invoke(editorId) ?? [];

    public IReadOnlySet<FormKey>? LinkValues(string recordType, RecordLink link) => _linkValues?.Invoke(recordType, link);

    public IReadOnlyList<FormKey>? FormsOf(string recordType) => _formsOf?.Invoke(recordType);

    public int? ObjectModPropertyId(string recordType, string name) => ObjectModPropertyIds.Id(recordType, name);

    public string? ObjectModPropertyName(string recordType, int id) => ObjectModPropertyIds.Name(recordType, id);

    public IRecordContext? Record(FormKey form, string recordType) => _record?.Invoke(form, recordType);

    public ReferencePlacement? Placement(FormKey reference) => _placement?.Invoke(reference);

    public int? TimesPlaced(FormKey baseObject) => _timesPlaced?.Invoke(baseObject);

    public int? QuestsPointingAt(FormKey form) => _questsPointingAt?.Invoke(form);

    public IReadOnlySet<ModKey> GamePlugins => Data.LoadOrder.Official;

    public GameData Data { get; }

    public IReadOnlyList<ModKey> LoadOrder { get; }

    public IReadOnlyList<UnresolvedLink> UnresolvedLinks() => _unresolvedLinks?.Value ?? [];

    public IReadOnlyList<NewForms> NewForms() => _walk.Value.NewForms;

    public IReadOnlyList<DeletedRecord> DeletedRecords() => _walk.Value.Deleted;

    public IReadOnlyList<DeletedNavmesh> DeletedNavmeshes() => _deletedNavmeshes.Value;

    public IReadOnlyList<MergedList> MergedLists() => _merged.Value;

    public IReadOnlyList<RegressedRecord> Regressions() => _regressed.Value;

    public IReadOnlyList<PrevisFault> PrevisFaults() => _previs.Value;

    public FaceGenReading FaceGen() => _faceGen.Value;

    public VoiceReading VoiceLines() => _voiceLines.Value;

    public IReadOnlyList<AssetFault> AssetFaults() => _assetFaults.Value;

    public BodySlideBuilds? BodySlideBuilds() => _bodySlideBuilds.Value;

    public IReadOnlyList<IdenticalRecord> IdenticalRecords(bool full) => (full ? _sameAsMaster : _sameAsOrigin).Value;

    public Version? GameVersion => _gameVersion.Value;

    public ScriptExtender? ScriptExtender => SupportedGames.Extender(Release);

    public Version? ExtenderVersion => _extenderVersion.Value;

    public IReadOnlyList<ExtenderPlugin> ExtenderPlugins => field ??= ExtenderPluginReader.Of(Data);

    public IReadOnlyList<OutsideRun> OutsideRuns => _outsideRuns?.Invoke() ?? [];

    public IReadOnlyList<RuntimeFramework> RuntimeFrameworks => _runtimeLayers is null ? [] : Patching.RuntimeFrameworks.Of(_runtimeLayers());

    public IReadOnlyList<string> GameFolderFiles =>
    [
        .. (Directory.Exists(Data.Source.GameDirectory) ? Directory.EnumerateFiles(Data.Source.GameDirectory).Select(Path.GetFileName).OfType<string>() : [])
            .Concat(Data.Loose.GameFiles.Where(f => !f.Contains('/', StringComparison.Ordinal)))
            .Distinct(StringComparer.OrdinalIgnoreCase),
    ];

    public ArchiveListing Archives => field ??= ArchiveFiles.Of(Data);

    public IReadOnlyList<ListedPlugin> Plugins => field ??= [.. Data.LoadOrder.Plugins.Select(p => new ListedPlugin(p.ModKey, p.Enabled, p.Header, p.Problem, p.Master))];

    public string Language { get; }

    public bool IsActive(ModKey plugin) => _active.Contains(plugin);

    public ModKey? ActivePlugin(string fileName) => _byFileName.TryGetValue(fileName, out var plugin) ? (ModKey?)plugin : null;

    public FormKey? FindKeyword(string editorId) => _keywords.TryGetValue(editorId, out var keyword) ? keyword : null;

    public string? KeywordEditorId(FormKey keyword) => _keywordIds.GetValueOrDefault(keyword);

    public string? KeywordType(FormKey keyword) => _keywordTypes.GetValueOrDefault(keyword);

    public IEnumerable<FormKey> Keywords => _keywordIds.Keys;

    public bool FileExists(string path) => Data.TryGet(path, out _);

    /// <summary>The mod that installs the winning file, or the archive holding it; null when no mod does.</summary>
    public string? ModOf(string path)
    {
        if (!Data.TryGet(path, out var file))
        {
            return null;
        }
        return file.Installed.Layer.Mod?.Name;
    }

    public uint? Checksum(string path)
    {
        using var file = OpenFile(path);
        return file is null ? null : Modlists.Bash.Crc32.Of(file);
    }

    public Version? FileVersion(string path) => Data.LoosePath(path) is { } loose ? Modlists.Games.PeVersion.Of(loose) : null;

    public Stream? OpenFile(string path) => Data.TryGet(path, out var file) ? Data.OpenRead(file) : null;

    public InstalledFile? Installed(string path) =>
        Data.Stamp(path) is ({ } from, { } stamp) && Data.TryGet(path, out var file) ? new InstalledFile(Data, $"{from}|{file.Path}|{stamp.Length}|{stamp.Ticks}") : null;

    public bool IsLoose(string path) => Data.LoosePath(path) is not null;

    public IEnumerable<string> FilesUnder(string folder, bool nested = true) => Data.FilesUnder(folder, nested);

    public IEnumerable<string> EditScriptFiles(string folder) => _editScripts.Value?.Under(folder) ?? [];

    public Stream? OpenEditScript(string path) => _editScripts.Value?.Open(path);

    /// <summary>A context for a record, resolving keywords against this load order.</summary>
    /// <param name="record">The winning version.</param>
    /// <param name="kind">Its type.</param>
    /// <param name="plugin">The plugin it comes from.</param>
    public RecordContext ContextOf(Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter record, RecordKind kind, ModKey plugin) =>
        new(record, kind.Name, plugin, FindKeyword, _effects);
}
