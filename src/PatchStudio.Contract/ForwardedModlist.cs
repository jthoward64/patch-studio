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
    public virtual IReadOnlyList<ModKey> LoadOrder => modlist.LoadOrder;

    /// <inheritdoc/>
    public virtual IReadOnlyList<ListedPlugin> Plugins => modlist.Plugins;

    /// <inheritdoc/>
    public virtual IReadOnlyList<RuntimeFramework> RuntimeFrameworks => modlist.RuntimeFrameworks;

    /// <inheritdoc/>
    public virtual IReadOnlyList<string> GameFolderFiles => modlist.GameFolderFiles;

    /// <inheritdoc/>
    public virtual Version? GameVersion => modlist.GameVersion;

    /// <inheritdoc/>
    public virtual ScriptExtender? ScriptExtender => modlist.ScriptExtender;

    /// <inheritdoc/>
    public virtual Version? ExtenderVersion => modlist.ExtenderVersion;

    /// <inheritdoc/>
    public virtual IReadOnlyList<ExtenderPlugin> ExtenderPlugins => modlist.ExtenderPlugins;

    /// <inheritdoc/>
    public virtual IReadOnlyList<OutsideRun> OutsideRuns => modlist.OutsideRuns;

    /// <inheritdoc/>
    public virtual ArchiveListing Archives => modlist.Archives;

    /// <inheritdoc/>
    public virtual IReadOnlyList<UnresolvedLink> UnresolvedLinks() => modlist.UnresolvedLinks();

    /// <inheritdoc/>
    public virtual IReadOnlyList<NewForms> NewForms() => modlist.NewForms();

    /// <inheritdoc/>
    public virtual IReadOnlyList<DeletedRecord> DeletedRecords() => modlist.DeletedRecords();

    /// <inheritdoc/>
    public virtual IReadOnlyList<DeletedNavmesh> DeletedNavmeshes() => modlist.DeletedNavmeshes();

    /// <inheritdoc/>
    public virtual IReadOnlyList<MergedList> MergedLists() => modlist.MergedLists();

    /// <inheritdoc/>
    public virtual IReadOnlyList<RegressedRecord> Regressions() => modlist.Regressions();

    /// <inheritdoc/>
    public virtual IReadOnlyList<PrevisFault> PrevisFaults() => modlist.PrevisFaults();

    /// <inheritdoc/>
    public virtual FaceGenReading FaceGen() => modlist.FaceGen();

    /// <inheritdoc/>
    public virtual VoiceReading VoiceLines() => modlist.VoiceLines();

    /// <inheritdoc/>
    public virtual BodySlideBuilds? BodySlideBuilds() => modlist.BodySlideBuilds();

    /// <inheritdoc/>
    public virtual IReadOnlyList<IdenticalRecord> IdenticalRecords(bool full) => modlist.IdenticalRecords(full);

    /// <inheritdoc/>
    public virtual IEnumerable<FormKey> Keywords => modlist.Keywords;

    /// <inheritdoc/>
    public MeshShape.IMeshShape? MeshShape => modlist.MeshShape;

    /// <inheritdoc/>
    public virtual float? MeshFloat(string mesh, string name) => modlist.MeshFloat(mesh, name);

    /// <inheritdoc/>
    public bool OffersMissing => modlist.OffersMissing;

    /// <inheritdoc/>
    public virtual IReadOnlySet<ModKey>? GamePlugins => modlist.GamePlugins;

    /// <inheritdoc/>
    public virtual bool IsActive(ModKey plugin) => modlist.IsActive(plugin);

    /// <inheritdoc/>
    public virtual ModKey? ActivePlugin(string fileName) => modlist.ActivePlugin(fileName);

    /// <inheritdoc/>
    public virtual FormKey? FindKeyword(string editorId) => modlist.FindKeyword(editorId);

    /// <inheritdoc/>
    public virtual string? KeywordEditorId(FormKey keyword) => modlist.KeywordEditorId(keyword);

    /// <inheritdoc/>
    public virtual string? KeywordType(FormKey keyword) => modlist.KeywordType(keyword);

    /// <inheritdoc/>
    public virtual IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType) => modlist.KeywordsUsedOn(recordType);

    /// <inheritdoc/>
    public virtual bool? IsRecordType(FormKey form, string recordType) => modlist.IsRecordType(form, recordType);

    /// <inheritdoc/>
    public virtual IReadOnlyList<FormKey> FormsNamed(string editorId) => modlist.FormsNamed(editorId);

    /// <inheritdoc/>
    public virtual IRecordContext? Record(FormKey form, string recordType) => modlist.Record(form, recordType);

    /// <inheritdoc/>
    public virtual IReadOnlySet<FormKey>? LinkValues(string recordType, RecordLink link) => modlist.LinkValues(recordType, link);

    /// <inheritdoc/>
    public virtual IReadOnlyList<FormKey>? FormsOf(string recordType) => modlist.FormsOf(recordType);

    /// <inheritdoc/>
    public virtual IReadOnlyList<FormKey> Made(string recordType) => modlist.Made(recordType);

    /// <inheritdoc/>
    public virtual int? ObjectModPropertyId(string recordType, string name) => modlist.ObjectModPropertyId(recordType, name);

    /// <inheritdoc/>
    public virtual string? ObjectModPropertyName(string recordType, int id) => modlist.ObjectModPropertyName(recordType, id);

    /// <inheritdoc/>
    public virtual ReferencePlacement? Placement(FormKey reference) => modlist.Placement(reference);

    /// <inheritdoc/>
    public virtual int? TimesPlaced(FormKey baseObject) => modlist.TimesPlaced(baseObject);

    /// <inheritdoc/>
    public virtual int? QuestsPointingAt(FormKey form) => modlist.QuestsPointingAt(form);

    /// <inheritdoc/>
    public virtual bool FileExists(string path) => modlist.FileExists(path);

    /// <inheritdoc/>
    public virtual bool IsLoose(string path) => modlist.IsLoose(path);

    /// <inheritdoc/>
    public virtual bool IsPicked(string path) => modlist.IsPicked(path);

    /// <inheritdoc/>
    public virtual string? ModOf(string path) => modlist.ModOf(path);

    /// <inheritdoc/>
    public virtual uint? Checksum(string path) => modlist.Checksum(path);

    /// <inheritdoc/>
    public virtual Version? FileVersion(string path) => modlist.FileVersion(path);

    /// <inheritdoc/>
    public virtual IReadOnlyList<AssetFault> AssetFaults() => modlist.AssetFaults();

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
