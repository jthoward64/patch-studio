// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Export;

/// <summary>The modlist with an export's loose files installed after every other mod.</summary>
/// <param name="modlist">The modlist exported from.</param>
/// <param name="folder">Where the export was written, laid out like the data folder.</param>
/// <param name="files">The files it wrote, relative to <paramref name="folder"/>.</param>
internal sealed class ExportOverlay(IModlistContext modlist, string folder, IEnumerable<string> files) : IModlistContext
{
    private readonly Dictionary<string, string> _files =
        files.ToDictionary(DataPath.Normalize, f => Path.Combine(folder, f), StringComparer.OrdinalIgnoreCase);

    public GameRelease Release => modlist.Release;

    public string Language => modlist.Language;

    public IReadOnlyList<ModKey> LoadOrder => modlist.LoadOrder;

    public IEnumerable<FormKey> Keywords => modlist.Keywords;

    public Contract.Coverage.ICoverage? Coverage => modlist.Coverage;

    public bool OffersMissing => modlist.OffersMissing;

    public bool IsActive(ModKey plugin) => modlist.IsActive(plugin);

    public ModKey? ActivePlugin(string fileName) => modlist.ActivePlugin(fileName);

    public FormKey? FindKeyword(string editorId) => modlist.FindKeyword(editorId);

    public string? KeywordEditorId(FormKey keyword) => modlist.KeywordEditorId(keyword);

    public string? KeywordType(FormKey keyword) => modlist.KeywordType(keyword);

    public bool? IsRecordType(FormKey form, string recordType) => modlist.IsRecordType(form, recordType);

    public IReadOnlySet<FormKey>? LinkValues(string recordType, RecordLink link) => modlist.LinkValues(recordType, link);

    public IReadOnlyList<FormKey>? FormsOf(string recordType) => modlist.FormsOf(recordType);

    public int? ObjectModPropertyId(string recordType, string name) => modlist.ObjectModPropertyId(recordType, name);

    public string? ObjectModPropertyName(string recordType, int id) => modlist.ObjectModPropertyName(recordType, id);

    public IReadOnlySet<ModKey>? GamePlugins => modlist.GamePlugins;

    public bool FileExists(string path) => _files.ContainsKey(DataPath.Normalize(path)) || modlist.FileExists(path);

    public bool IsLoose(string path) => _files.ContainsKey(DataPath.Normalize(path)) || modlist.IsLoose(path);

    public Stream? OpenFile(string path) =>
        _files.TryGetValue(DataPath.Normalize(path), out var full) ? File.OpenRead(full) : modlist.OpenFile(path);

    public IEnumerable<string> FilesUnder(string folder)
    {
        var normalized = DataPath.Normalize(folder);
        var prefix = normalized.Length == 0 ? "" : normalized + "/";
        return modlist.FilesUnder(folder).Concat(_files.Keys.Where(p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType) => modlist.KeywordsUsedOn(recordType);
}
