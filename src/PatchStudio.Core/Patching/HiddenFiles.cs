// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist without some of its data files, as frameworks see it once the project has taken those files' rules in.</summary>
/// <param name="modlist">The modlist.</param>
/// <param name="hidden">The files left out, as data folder paths.</param>
internal sealed class HiddenFiles(IModlistContext modlist, IEnumerable<string> hidden) : IModlistContext
{
    private readonly HashSet<string> _hidden = hidden.Select(DataPath.Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);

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

    public bool FileExists(string path) => !Hides(path) && modlist.FileExists(path);

    public bool IsLoose(string path) => !Hides(path) && modlist.IsLoose(path);

    public Stream? OpenFile(string path) => Hides(path) ? null : modlist.OpenFile(path);

    public IEnumerable<string> FilesUnder(string folder) => modlist.FilesUnder(folder).Where(p => !Hides(p));

    public IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType) => modlist.KeywordsUsedOn(recordType);

    private bool Hides(string path) => _hidden.Contains(DataPath.Normalize(path));
}
