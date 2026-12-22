// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Analysis;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Binary.Streams;
using Mutagen.Bethesda.Plugins.Masters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Strings;
using PatchStudio.Core.Modlists.VirtualFiles;

namespace PatchStudio.Core.Modlists.Reading;

/// <summary>Opens plugins as the game loads them: from its data folder, with strings in its language.</summary>
public sealed class PluginReader
{
    private readonly DataFileSystem _fileSystem;
    private readonly GameData _data;

    // with LocalAppData unset, Mutagen finds Plugins.txt through Proton, rereading every Steam app manifest on each
    // localized plugin open; an empty folder gives it no listing, and string archives still match by plugin name
    static PluginReader()
    {
        if (!OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("LocalAppData") is null)
        {
            Environment.SetEnvironmentVariable("LocalAppData", Path.Combine(Path.GetTempPath(), "PatchStudio", "LocalAppData"));
        }
    }

    public PluginReader(GameData data)
    {
        _data = data;
        _fileSystem = data.FileSystem;
        Language = data.Language;
        Parameters = new BinaryReadParameters
        {
            FileSystem = _fileSystem,
            StringsParam = new StringsReadParameters { TargetLanguage = Language },
        };
    }

    public Language Language { get; }

    /// <summary>Read parameters for Mutagen calls beyond <see cref="Open"/>.</summary>
    public BinaryReadParameters Parameters { get; }

    /// <returns>A lazily read view of the plugin; dispose it when done.</returns>
    /// <remarks>A plugin of a disabled mod the load order does not have is opened from that mod.</remarks>
    public IModDisposeGetter Open(ModKey plugin) => ModFactory.ImportGetter(PathOf(plugin), _data.Source.Release, Parameters);

    /// <returns>Every record the plugin holds and its type, read from record headers alone; a FormKey the plugin repeats, as often as it does.</returns>
    public IReadOnlyList<(FormKey FormKey, RecordType Type)> Headers(ModKey plugin)
    {
        var release = _data.Source.Release;
        var path = PathOf(plugin);
        using var stream = new MutagenBinaryReadStream(path, new ParsingMeta(release, plugin, SeparatedMasterPackage.Factory(release, path, null, _fileSystem)) { FileSystem = _fileSystem });
        List<(FormKey, RecordType)> headers = [];
        // declining every record keeps the locator from indexing them, which throws on a repeated FormKey
        RecordLocator.GetLocations(stream, additionalCriteria: (read, header) =>
        {
            headers.Add((read.MetaData.MasterReferences.GetFormKey(header.FormID, reference: false), header.RecordType));
            return false;
        });
        return headers;
    }

    private ModPath PathOf(ModKey plugin) =>
        new(plugin, _data.Loose.TryGet(plugin.FileName, out _) ? Path.Combine(_fileSystem.DataFolder, plugin.FileName) : DisabledMods.Of(_data).File(plugin)?.FullPath ?? Path.Combine(_fileSystem.DataFolder, plugin.FileName));
}
