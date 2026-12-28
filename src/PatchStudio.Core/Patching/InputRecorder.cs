// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist one run's Recipes or one health check are asked through, gathering what they read of it: whether they read the plugins,
/// the types of the records read, files and folder listings.</summary>
/// <param name="modlist">The modlist as the run's Recipes see it.</param>
internal sealed class InputRecorder(IModlistContext modlist) : ForwardedModlist(modlist)
{
    private readonly ConcurrentDictionary<string, byte> _types = new(StringComparer.Ordinal);

    private int _plugins;

    private int _listed;

    public IEnumerable<string> Types => _types.Keys;

    /// <summary>Whether anything the plugins give was read: the load order, a record, a keyword, a placement.</summary>
    public bool PluginsRead => Volatile.Read(ref _plugins) != 0;

    /// <summary>Whether the listing of every plugin, enabled or not, was read.</summary>
    public bool ListedRead => Volatile.Read(ref _listed) != 0;

    public FileReads Read { get; } = new();

    /// <summary>Counts a type as read, such as that of a record asked about.</summary>
    public void Type(string recordType)
    {
        Given();
        _types.TryAdd(recordType, 0);
    }

    public override IReadOnlyList<ModKey> LoadOrder => Given(Inner.LoadOrder);

    public override Version? GameVersion => Given(Inner.GameVersion);

    public override ScriptExtender? ScriptExtender => Given(Inner.ScriptExtender);

    public override Version? ExtenderVersion => Given(Inner.ExtenderVersion);

    public override IReadOnlyList<ExtenderPlugin> ExtenderPlugins => Given(Inner.ExtenderPlugins);

    public override IReadOnlyList<OutsideRun> OutsideRuns => Given(Inner.OutsideRuns);

    public override BodySlideBuilds? BodySlideBuilds()
    {
        var built = Inner.BodySlideBuilds();
        foreach (var file in built?.Files ?? [])
        {
            Read.File(file);
        }
        foreach (var folder in built?.Folders ?? [])
        {
            Read.Listing(folder, nested: true);
        }
        return built;
    }

    public override IReadOnlyList<RuntimeFramework> RuntimeFrameworks => Given(Inner.RuntimeFrameworks);

    public override IReadOnlyList<string> GameFolderFiles => Given(Inner.GameFolderFiles);

    public override ArchiveListing Archives
    {
        get
        {
            Read.Listing("", nested: false);
            return Given(Inner.Archives);
        }
    }

    public override IReadOnlyList<ListedPlugin> Plugins
    {
        get
        {
            Volatile.Write(ref _listed, 1);
            return Given(Inner.Plugins);
        }
    }

    public override IEnumerable<FormKey> Keywords => Given(Inner.Keywords);

    public override IReadOnlyList<UnresolvedLink> UnresolvedLinks() => Given(Inner.UnresolvedLinks());

    public override IReadOnlyList<NewForms> NewForms() => Given(Inner.NewForms());

    public override IReadOnlyList<DeletedRecord> DeletedRecords() => Given(Inner.DeletedRecords());

    public override IReadOnlyList<DeletedNavmesh> DeletedNavmeshes() => Given(Inner.DeletedNavmeshes());

    public override IReadOnlyList<MergedList> MergedLists() => Given(Inner.MergedLists());

    public override IReadOnlyList<RegressedRecord> Regressions() => Given(Inner.Regressions());

    public override IReadOnlyList<PrevisFault> PrevisFaults() => Given(Inner.PrevisFaults());

    public override IReadOnlyList<IdenticalRecord> IdenticalRecords(bool full) => Given(Inner.IdenticalRecords(full));

    public override IReadOnlySet<ModKey>? GamePlugins => Given(Inner.GamePlugins);

    public override bool IsActive(ModKey plugin) => Given(Inner.IsActive(plugin));

    public override ModKey? ActivePlugin(string fileName) => Given(Inner.ActivePlugin(fileName));

    public override FormKey? FindKeyword(string editorId) => Given(Inner.FindKeyword(editorId));

    public override string? KeywordEditorId(FormKey keyword) => Given(Inner.KeywordEditorId(keyword));

    public override string? KeywordType(FormKey keyword) => Given(Inner.KeywordType(keyword));

    public override bool? IsRecordType(FormKey form, string recordType) => Given(Inner.IsRecordType(form, recordType));

    public override IReadOnlyList<FormKey> FormsNamed(string editorId) => Given(Inner.FormsNamed(editorId));

    public override IReadOnlySet<FormKey>? LinkValues(string recordType, RecordLink link) => Given(Inner.LinkValues(recordType, link));

    public override int? ObjectModPropertyId(string recordType, string name) => Given(Inner.ObjectModPropertyId(recordType, name));

    public override string? ObjectModPropertyName(string recordType, int id) => Given(Inner.ObjectModPropertyName(recordType, id));

    public override ReferencePlacement? Placement(FormKey reference) => Given(Inner.Placement(reference));

    public override int? TimesPlaced(FormKey baseObject) => Given(Inner.TimesPlaced(baseObject));

    public override IRecordContext? Record(FormKey form, string recordType)
    {
        Type(recordType);
        return Inner.Record(form, recordType);
    }

    public override IReadOnlyList<FormKey> Made(string recordType)
    {
        Type(recordType);
        return Inner.Made(recordType);
    }

    public override IReadOnlyList<FormKey>? FormsOf(string recordType)
    {
        Type(recordType);
        return Inner.FormsOf(recordType);
    }

    public override IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType)
    {
        Type(recordType);
        return Inner.KeywordsUsedOn(recordType);
    }

    public override int? QuestsPointingAt(FormKey form)
    {
        Type("Quest");
        return Inner.QuestsPointingAt(form);
    }

    public override bool FileExists(string path)
    {
        Read.File(path);
        return Inner.FileExists(path);
    }

    public override string? ModOf(string path)
    {
        Read.File(path);
        return Inner.ModOf(path);
    }

    public override uint? Checksum(string path)
    {
        Read.File(path);
        return Inner.Checksum(path);
    }

    public override Version? FileVersion(string path)
    {
        Read.File(path);
        return Inner.FileVersion(path);
    }

    public override bool IsLoose(string path)
    {
        Read.File(path);
        return Inner.IsLoose(path);
    }

    public override bool IsPicked(string path)
    {
        Read.File(path);
        return Inner.IsPicked(path);
    }

    public override float? MeshFloat(string mesh, string name)
    {
        Read.File(mesh);
        return Inner.MeshFloat(mesh, name);
    }

    public override FaceGenReading FaceGen()
    {
        Read.Listing(NpcFields.FaceGenMeshes, nested: true);
        return Given(Inner.FaceGen());
    }

    public override VoiceReading VoiceLines()
    {
        Read.Listing(Voice.VoiceScan.Folder, nested: true);
        return Given(Inner.VoiceLines());
    }

    public override IReadOnlyList<AssetFault> AssetFaults()
    {
        Read.Listing(AssetScan.Materials, nested: true);
        Read.Listing(AssetScan.Textures, nested: true);
        return Inner.AssetFaults();
    }

    public override Stream? OpenFile(string path)
    {
        Read.File(path);
        return Inner.OpenFile(path);
    }

    public override InstalledFile? Installed(string path)
    {
        Read.File(path);
        return Inner.Installed(path);
    }

    public override IEnumerable<string> FilesUnder(string folder, bool nested = true)
    {
        Read.Listing(folder, nested);
        return Inner.FilesUnder(folder, nested);
    }

    private void Given() => Volatile.Write(ref _plugins, 1);

    private T Given<T>(T read)
    {
        Given();
        return read;
    }
}
