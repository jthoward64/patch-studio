// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Strings;
using PatchStudio.Core.Modlists.Games;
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
        _fileSystem = new DataFileSystem(data);
        Language = GameLanguage.Of(data.Source);
        Parameters = new BinaryReadParameters
        {
            FileSystem = _fileSystem,
            StringsParam = new StringsReadParameters { TargetLanguage = Language },
        };
    }

    public Language Language { get; }

    /// <summary>Read parameters for Mutagen calls beyond <see cref="Open"/>.</summary>
    public BinaryReadParameters Parameters { get; }

    /// <summary>A plugin outside the data folder, such as one Spriggit wrote.</summary>
    /// <returns>A lazily read view of the plugin; dispose it when done.</returns>
    public IModDisposeGetter OpenFile(string path) =>
        ModFactory.ImportGetter(new ModPath(path), _data.Source.Release, new BinaryReadParameters { StringsParam = Parameters.StringsParam });

    /// <returns>A lazily read view of the plugin; dispose it when done.</returns>
    public IModDisposeGetter Open(ModKey plugin) =>
        ModFactory.ImportGetter(new ModPath(plugin, Path.Combine(_fileSystem.DataFolder, plugin.FileName)), _data.Source.Release, Parameters);
}
