// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Modlists;

/// <summary>A modlist that answers as another does, for one that differs only in its data files.</summary>
/// <param name="modlist">The modlist asked.</param>
internal abstract class ForwardedModlist(IModlistContext modlist) : IModlistContext
{
    /// <summary>The modlist asked.</summary>
    protected IModlistContext Inner => modlist;

    public GameRelease Release => modlist.Release;

    public string Language => modlist.Language;

    public IReadOnlyList<ModKey> LoadOrder => modlist.LoadOrder;

    public IEnumerable<FormKey> Keywords => modlist.Keywords;

    public Contract.Coverage.ICoverage? Coverage => modlist.Coverage;

    public bool OffersMissing => modlist.OffersMissing;

    public IReadOnlySet<ModKey>? GamePlugins => modlist.GamePlugins;

    public bool IsActive(ModKey plugin) => modlist.IsActive(plugin);

    public ModKey? ActivePlugin(string fileName) => modlist.ActivePlugin(fileName);

    public FormKey? FindKeyword(string editorId) => modlist.FindKeyword(editorId);

    public string? KeywordEditorId(FormKey keyword) => modlist.KeywordEditorId(keyword);

    public string? KeywordType(FormKey keyword) => modlist.KeywordType(keyword);

    public IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType) => modlist.KeywordsUsedOn(recordType);

    public bool? IsRecordType(FormKey form, string recordType) => modlist.IsRecordType(form, recordType);

    public IReadOnlyList<FormKey> FormsNamed(string editorId) => modlist.FormsNamed(editorId);

    public IRecordContext? Record(FormKey form, string recordType) => modlist.Record(form, recordType);

    public IReadOnlySet<FormKey>? LinkValues(string recordType, RecordLink link) => modlist.LinkValues(recordType, link);

    public IReadOnlyList<FormKey>? FormsOf(string recordType) => modlist.FormsOf(recordType);

    public int? ObjectModPropertyId(string recordType, string name) => modlist.ObjectModPropertyId(recordType, name);

    public string? ObjectModPropertyName(string recordType, int id) => modlist.ObjectModPropertyName(recordType, id);

    public ReferencePlacement? Placement(FormKey reference) => modlist.Placement(reference);

    public virtual bool FileExists(string path) => modlist.FileExists(path);

    public virtual bool IsLoose(string path) => modlist.IsLoose(path);

    public virtual Stream? OpenFile(string path) => modlist.OpenFile(path);

    public virtual IEnumerable<string> FilesUnder(string folder) => modlist.FilesUnder(folder);
}
