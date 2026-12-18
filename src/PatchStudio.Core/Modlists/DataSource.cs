// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists.Games;

namespace PatchStudio.Core.Modlists;

/// <summary>Where a modlist's data comes from.</summary>
/// <param name="Release">The game.</param>
/// <param name="Layers">Lowest priority first: the game's <c>Data</c>, mods and overwrite as the mod manager orders them, then files written into a deployed <c>Data</c>.</param>
/// <param name="PluginsFile">The <c>plugins.txt</c> giving the load order.</param>
/// <param name="ManagedRoots">Folders a mod manager deploys from; symlinks into them are deployed copies, not data of their own.</param>
/// <param name="IniFiles">The game's INI files, lowest priority first; some may not exist.</param>
/// <param name="ModsDirectory">The mod manager's folder of mods, when the data comes from one.</param>
/// <param name="EditScripts">The <c>Edit Scripts</c> folder of the xEdit the mod manager runs for the game; null when it runs none we know of.</param>
public sealed record DataSource(
    GameRelease Release,
    IReadOnlyList<DataLayer> Layers,
    string PluginsFile,
    IReadOnlyList<string> ManagedRoots,
    IReadOnlyList<string> IniFiles,
    string? ModsDirectory = null,
    string? EditScripts = null)
{
    /// <summary>The mods the profile has but leaves off, lowest priority first; none load, so none are in <see cref="Layers"/>.</summary>
    public IReadOnlyList<DataLayer> Disabled { get; init; } = [];

    /// <summary>The programs the mod manager runs for the game, as paths on this host; some may not exist.</summary>
    public IReadOnlyList<string> Executables { get; init; } = [];

    /// <summary>The game's install folder, holding its <c>Data</c> folder.</summary>
    public string GameDirectory => Path.GetDirectoryName(Layers[0].Root)!;

    public IEnumerable<DataLayer> Mods => Layers.Where(l => l.Kind == DataLayerKind.Mod);

    /// <summary>No <c>plugins.txt</c>, so only the game's implicit and Creation Club plugins load.</summary>
    public bool PluginsFileMissing => !File.Exists(PluginsFile);

    /// <returns>The names that match none of the mods.</returns>
    public IReadOnlyList<string> UnknownMods(IEnumerable<string> modNames)
    {
        var known = Mods.Select(m => m.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. modNames.Where(m => !known.Contains(m))];
    }

    /// <summary>The same data without the named mods; files they deployed stay ignored.</summary>
    public DataSource Excluding(IEnumerable<string> modNames)
    {
        var excluded = modNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Without(l => excluded.Contains(l.Name));
    }

    /// <summary>The game's own <c>Data</c> folder, including whatever a mod manager deployed into it.</summary>
    /// <param name="release">The game.</param>
    /// <param name="gameDirectory">The game's install folder.</param>
    /// <param name="pluginsFile">The <c>plugins.txt</c> giving the load order.</param>
    /// <param name="iniDirectory">Folder holding the user's INIs, such as <c>My Games/Skyrim Special Edition</c>.</param>
    public static DataSource FromGameData(GameRelease release, string gameDirectory, string pluginsFile, string? iniDirectory = null) =>
        new(release, [GameLayer(gameDirectory, IdentityMap.Instance)], pluginsFile, [], GameIniFiles.Find(release, gameDirectory, iniDirectory));

    private DataSource Without(Func<DataLayer, bool> excluded) =>
        this with { Layers = [.. Layers.Where(l => l.Kind != DataLayerKind.Mod || !excluded(l))] };

    internal static DataLayer GameLayer(string gameDirectory, IDataPathMap map) =>
        new(DataLayerKind.Game, Path.Combine(gameDirectory, "Data"), null, map);
}
