// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Records;

namespace PatchStudio.Tests.Support;

/// <summary>A modlist of in-memory plugins, without a data folder.</summary>
public sealed class TestModlist(GameRelease release, params IModGetter[] plugins) : IModlistContext
{
    private readonly Dictionary<FormKey, string> _keywords = plugins
        .SelectMany(p => p.EnumerateMajorRecords().Where(r => r.GetType().Name is "Keyword"))
        .Where(k => k.EditorID is not null)
        .ToDictionary(k => k.FormKey, k => k.EditorID!);

    public Dictionary<string, string> Files { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    public GameRelease Release => release;

    public ScriptExtender? ScriptExtender => SupportedGames.Extender(release);

    public IEnumerable<FormKey> Keywords => _keywords.Keys;

    public IReadOnlyList<ModKey> LoadOrder { get; } = [.. plugins.Select(p => p.ModKey)];

    public string Language { get; set; } = "ENGLISH";

    public IMeshShape? MeshShape { get; set; }

    /// <summary>Meshes' float extra data, by the mesh's path and the data's name.</summary>
    public Dictionary<(string Mesh, string Name), float> MeshFloats { get; } = [];

    public float? MeshFloat(string mesh, string name) =>
        MeshFloats.FirstOrDefault(m => string.Equals(m.Key.Mesh, Normalize(mesh), StringComparison.OrdinalIgnoreCase) && string.Equals(m.Key.Name, name, StringComparison.OrdinalIgnoreCase)) is { Key.Mesh: not null } found
            ? found.Value : null;

    public bool OffersMissing { get; set; }

    public IReadOnlySet<ModKey>? GamePlugins { get; set; }

    public bool IsActive(ModKey plugin) => plugins.Any(p => p.ModKey == plugin);

    public ModKey? ActivePlugin(string fileName) => LoadOrder.FirstOrDefault(p => p.FileName.String.Equals(fileName, StringComparison.OrdinalIgnoreCase)) is { IsNull: false } plugin ? (ModKey?)plugin : null;

    // the last plugin to define an editor ID wins it, as in the load order
    public FormKey? FindKeyword(string editorId) =>
        _keywords.LastOrDefault(k => string.Equals(k.Value, editorId, StringComparison.OrdinalIgnoreCase)) is { Value: not null } found ? found.Key : null;

    public string? KeywordEditorId(FormKey keyword) => _keywords.GetValueOrDefault(keyword);

    // the last plugin to change a record wins it, as in the load order; records only, not object mods
    public IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>> KeywordsUsedOn(string recordType) =>
        plugins.SelectMany(p => p.EnumerateMajorRecords())
            .Where(r => r.GetType().Name == recordType)
            .GroupBy(r => r.FormKey)
            .SelectMany(g => (g.Last() as IKeywordedGetter)?.Keywords?.Select(k => (Keyword: k.FormKey, Origin: g.Key.ModKey)) ?? [])
            .GroupBy(u => u.Keyword)
            .ToDictionary(g => g.Key, IReadOnlySet<ModKey> (g) => g.Select(u => u.Origin).ToHashSet());

    /// <summary>Text as a UTF-16 LE file with a byte order mark, as interface translations must be.</summary>
    public static byte[] Utf16(string text) => [.. System.Text.Encoding.Unicode.GetPreamble(), .. System.Text.Encoding.Unicode.GetBytes(text)];

    /// <summary>Files given as bytes, such as UTF-16 translation files.</summary>
    public Dictionary<string, byte[]> Binary { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    public bool FileExists(string path) => Files.ContainsKey(Normalize(path)) || Binary.ContainsKey(Normalize(path));

    /// <summary>Whether its text files count as installed, each by its path and content, so what is read from them is kept.</summary>
    public bool Installs { get; set; }

    public InstalledFile? Installed(string path) => Installs && Files.TryGetValue(Normalize(path), out var text) ? new InstalledFile(this, $"{Normalize(path)}|{text}") : null;

    /// <summary>Paths of files that sit in an archive; every other file is loose.</summary>
    public HashSet<string> Archived { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    public bool IsLoose(string path) => FileExists(path) && !Archived.Contains(Normalize(path));

    /// <summary>The mod giving each file that one gives, by path.</summary>
    public Dictionary<string, string> Mods { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    public string? ModOf(string path) => Mods.GetValueOrDefault(Normalize(path));

    /// <summary>CRC-32s of files, by path; one it lacks has 0.</summary>
    public Dictionary<string, uint> Checksums { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    public uint? Checksum(string path) => FileExists(path) ? Checksums.GetValueOrDefault(Normalize(path)) : null;

    /// <summary>File versions of DLLs, by path.</summary>
    public Dictionary<string, Version> Versions { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    public Version? FileVersion(string path) => Versions.GetValueOrDefault(Normalize(path));

    /// <summary>The plugins by their headers, as a modlist lists them; none where the host does not say.</summary>
    public IReadOnlyList<ListedPlugin> Plugins { get; set; } = [];

    /// <summary>Its plugins all enabled and loading, for <see cref="Plugins"/>.</summary>
    public IReadOnlyList<ListedPlugin> AllLoaded =>
        [.. plugins.Select(p => new ListedPlugin(p.ModKey, true, new PluginHeader([.. p.MasterReferences.Select(m => m.Master)], p.ModKey.Type == ModType.Light || p.IsSmallMaster, 1.7f, null), null, null))];

    /// <summary>Paths, of the data folder or Edit Scripts, whose reading fails as a damaged archive entry does.</summary>
    public HashSet<string> Broken { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>How many times each file was opened, by its normalised path.</summary>
    public System.Collections.Concurrent.ConcurrentDictionary<string, int> Opened { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Stream? OpenFile(string path) =>
        Opened.AddOrUpdate(Normalize(path), 1, (_, n) => n + 1) > 0 && Broken.Contains(Normalize(path)) ? throw new IOException($"Cannot read {path}")
        : Binary.TryGetValue(Normalize(path), out var bytes) ? new MemoryStream(bytes)
        : Files.TryGetValue(Normalize(path), out var text) ? new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text))
        : null;

    /// <summary>Files of xEdit's Edit Scripts folder, by path relative to it.</summary>
    public Dictionary<string, string> EditScripts { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    public IEnumerable<string> EditScriptFiles(string folder) =>
        EditScripts.Keys.Where(p => p.StartsWith(Normalize(folder).Trim('/') is { Length: > 0 } f ? f + "/" : "", StringComparison.OrdinalIgnoreCase));

    public Stream? OpenEditScript(string path) =>
        Broken.Contains(Normalize(path)) ? throw new IOException($"Cannot read {path}")
        : EditScripts.TryGetValue(Normalize(path), out var text) ? new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text)) : null;

    public IEnumerable<string> FilesUnder(string folder, bool nested = true) =>
        Files.Keys.Concat(Binary.Keys).Where(p => Normalize(folder).Trim('/') is var f
            && p.StartsWith(f.Length > 0 ? f + "/" : "", StringComparison.OrdinalIgnoreCase)
            && (nested || p.IndexOf('/', f.Length > 0 ? f.Length + 1 : 0, StringComparison.Ordinal) < 0));

    public string? KeywordType(FormKey keyword) => (Winner(keyword) as Mutagen.Bethesda.Fallout4.IKeywordGetter)?.Type?.ToString();

    public bool? IsRecordType(FormKey form, string recordType) => Winner(form)?.GetType().Name == recordType;

    public int? ObjectModPropertyId(string recordType, string name) => PatchStudio.Core.Records.ObjectModPropertyIds.Id(recordType, name);

    public string? ObjectModPropertyName(string recordType, int id) => PatchStudio.Core.Records.ObjectModPropertyIds.Name(recordType, id);

    public IReadOnlyList<FormKey>? FormsOf(string recordType) =>
        [.. plugins.SelectMany(p => p.EnumerateMajorRecords()).Where(r => r.GetType().Name == recordType && ReferenceEquals(Winner(r.FormKey), r)).Select(r => r.FormKey)];

    public IReadOnlySet<FormKey>? LinkValues(string recordType, PatchStudio.Contract.Edits.RecordLink link) =>
        plugins.SelectMany(p => p.EnumerateMajorRecords()).Where(r => r.GetType().Name == recordType && ReferenceEquals(Winner(r.FormKey), r))
            .Select(r => Context(r).Link(link)).OfType<FormKey>().ToHashSet();

    /// <summary>How many times <see cref="FormsNamed"/> was called.</summary>
    public int EditorIdLookups { get; private set; }

    // every record carrying the editor ID, overrides included, each form once at its first such record in load order
    public IReadOnlyList<FormKey> FormsNamed(string editorId)
    {
        EditorIdLookups++;
        return [.. plugins.SelectMany(p => p.EnumerateMajorRecords())
            .Where(r => string.Equals(r.EditorID, editorId, StringComparison.OrdinalIgnoreCase)).Select(r => r.FormKey).Distinct()];
    }

    // the last plugin placing the reference, in a Skyrim or Fallout 4 cell; an exterior cell's worldspace
    /// <summary>How many times a base object is placed, for <see cref="TimesPlaced"/>; one it lacks is placed nowhere.</summary>
    public Dictionary<FormKey, int> Placed { get; } = [];

    /// <summary>How many quests point at a record, for <see cref="QuestsPointingAt"/>; one it lacks has none.</summary>
    public Dictionary<FormKey, int> Quests { get; } = [];

    public int? TimesPlaced(FormKey baseObject) => Placed.GetValueOrDefault(baseObject);

    public int? QuestsPointingAt(FormKey form) => Quests.GetValueOrDefault(form);

    public ReferencePlacement? Placement(FormKey reference)
    {
        foreach (var plugin in plugins.Reverse().OfType<Mutagen.Bethesda.Skyrim.ISkyrimModGetter>())
        {
            var worldspaces = plugin.Worldspaces.SelectMany(w => w.EnumerateMajorRecords<Mutagen.Bethesda.Skyrim.ICellGetter>().Select(c => (Cell: c.FormKey, World: w.FormKey)))
                .ToDictionary(c => c.Cell, c => c.World);
            foreach (var cell in plugin.EnumerateMajorRecords<Mutagen.Bethesda.Skyrim.ICellGetter>())
            {
                if (cell.Persistent.Concat(cell.Temporary).Any(r => r.FormKey == reference))
                {
                    return new ReferencePlacement(cell.FormKey, worldspaces.TryGetValue(cell.FormKey, out var world) ? world : null);
                }
            }
        }
        foreach (var plugin in plugins.Reverse().OfType<Mutagen.Bethesda.Fallout4.IFallout4ModGetter>())
        {
            var worldspaces = plugin.Worldspaces.SelectMany(w => w.EnumerateMajorRecords<Mutagen.Bethesda.Fallout4.ICellGetter>().Select(c => (Cell: c.FormKey, World: w.FormKey)))
                .ToDictionary(c => c.Cell, c => c.World);
            foreach (var cell in plugin.EnumerateMajorRecords<Mutagen.Bethesda.Fallout4.ICellGetter>())
            {
                if (cell.Persistent.Concat(cell.Temporary).Any(r => r.FormKey == reference))
                {
                    return new ReferencePlacement(cell.FormKey, worldspaces.TryGetValue(cell.FormKey, out var world) ? world : null);
                }
            }
        }
        return null;
    }

    public IRecordContext? Record(FormKey form, string recordType) => Winner(form) is { } record && record.GetType().Name == recordType ? Context(record) : null;

    /// <summary>A record's editor ID.</summary>
    public string? EditorId(FormKey form) => Winner(form)?.EditorID;

    public IRecordContext Context(IMajorRecordGetter record) => Context(record, record.FormKey.ModKey);

    /// <summary>A record as the last plugin to change it leaves it.</summary>
    public IRecordContext Context(IMajorRecordGetter record, ModKey winner) =>
        new RecordContext(record, record.GetType().Name, winner, FindKeyword, new EffectKeywords(Winner));

    // the last plugin's version of a record, as the load order leaves it
    private IMajorRecordGetter? Winner(FormKey key) => plugins.Reverse().SelectMany(p => p.EnumerateMajorRecords()).FirstOrDefault(r => r.FormKey == key);

    private static string Normalize(string path) => path.Replace('\\', '/');
}
