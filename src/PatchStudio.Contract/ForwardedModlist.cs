// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <summary>A modlist that answers as another does, but for the members a subclass overrides: its data files or its records.</summary>
/// <param name="modlist">The modlist asked.</param>
public abstract class ForwardedModlist(IModlistContext modlist) : IModlistContext
{
    /// <summary>The modlist asked.</summary>
    protected IModlistContext Inner => modlist;

    /// <inheritdoc/>
    public GameRelease Release => modlist.Release;

    /// <inheritdoc/>
    public string Language => modlist.Language;

    /// <inheritdoc/>
    public IReadOnlyList<ModKey> LoadOrder => modlist.LoadOrder;

    /// <inheritdoc/>
    public IEnumerable<FormKey> Keywords => modlist.Keywords;

    /// <inheritdoc/>
    public MeshShape.IMeshShape? MeshShape => modlist.MeshShape;

    /// <inheritdoc/>
    public virtual float? MeshFloat(string mesh, string name) => modlist.MeshFloat(mesh, name);

    /// <inheritdoc/>
    public bool OffersMissing => modlist.OffersMissing;

    /// <inheritdoc/>
    public IReadOnlySet<ModKey>? GamePlugins => modlist.GamePlugins;

    /// <inheritdoc/>
    public bool IsActive(ModKey plugin) => modlist.IsActive(plugin);

    /// <inheritdoc/>
    public ModKey? ActivePlugin(string fileName) => modlist.ActivePlugin(fileName);

    /// <inheritdoc/>
    public FormKey? FindKeyword(string editorId) => modlist.FindKeyword(editorId);

    /// <inheritdoc/>
    public string? KeywordEditorId(FormKey keyword) => modlist.KeywordEditorId(keyword);

    /// <inheritdoc/>
    public string? KeywordType(FormKey keyword) => modlist.KeywordType(keyword);

    /// <inheritdoc/>
    public virtual IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType) => modlist.KeywordsUsedOn(recordType);

    /// <inheritdoc/>
    public bool? IsRecordType(FormKey form, string recordType) => modlist.IsRecordType(form, recordType);

    /// <inheritdoc/>
    public IReadOnlyList<FormKey> FormsNamed(string editorId) => modlist.FormsNamed(editorId);

    /// <inheritdoc/>
    public virtual IRecordContext? Record(FormKey form, string recordType) => modlist.Record(form, recordType);

    /// <inheritdoc/>
    public IReadOnlySet<FormKey>? LinkValues(string recordType, RecordLink link) => modlist.LinkValues(recordType, link);

    /// <inheritdoc/>
    public virtual IReadOnlyList<FormKey>? FormsOf(string recordType) => modlist.FormsOf(recordType);

    /// <inheritdoc/>
    public virtual IReadOnlyList<FormKey> Made(string recordType) => modlist.Made(recordType);

    /// <inheritdoc/>
    public int? ObjectModPropertyId(string recordType, string name) => modlist.ObjectModPropertyId(recordType, name);

    /// <inheritdoc/>
    public string? ObjectModPropertyName(string recordType, int id) => modlist.ObjectModPropertyName(recordType, id);

    /// <inheritdoc/>
    public ReferencePlacement? Placement(FormKey reference) => modlist.Placement(reference);

    /// <inheritdoc/>
    public int? TimesPlaced(FormKey baseObject) => modlist.TimesPlaced(baseObject);

    /// <inheritdoc/>
    public virtual int? QuestsPointingAt(FormKey form) => modlist.QuestsPointingAt(form);

    /// <inheritdoc/>
    public virtual bool FileExists(string path) => modlist.FileExists(path);

    /// <inheritdoc/>
    public virtual bool IsLoose(string path) => modlist.IsLoose(path);

    /// <inheritdoc/>
    public virtual bool IsPicked(string path) => modlist.IsPicked(path);

    /// <inheritdoc/>
    public virtual Stream? OpenFile(string path) => modlist.OpenFile(path);

    /// <inheritdoc/>
    public virtual InstalledFile? Installed(string path) => modlist.Installed(path);

    /// <inheritdoc/>
    public virtual IEnumerable<string> FilesUnder(string folder, bool nested = true) => modlist.FilesUnder(folder, nested);

    /// <inheritdoc/>
    public IEnumerable<string> EditScriptFiles(string folder) => modlist.EditScriptFiles(folder);

    /// <inheritdoc/>
    public Stream? OpenEditScript(string path) => modlist.OpenEditScript(path);
}
