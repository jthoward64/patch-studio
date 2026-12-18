// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists.Games;

namespace PatchStudio.Core.Modlists.ModManagers.Vortex;

/// <summary>Game data as Vortex last deployed it, from its deployment manifests.</summary>
public static class VortexSource
{
    /// <param name="release">The game.</param>
    /// <param name="gameDirectory">The game's install folder.</param>
    /// <param name="pluginsFile">The <c>plugins.txt</c> giving the load order.</param>
    /// <param name="winePrefix">Prefix Vortex runs in, to resolve the Windows paths its manifests record.</param>
    /// <param name="iniDirectory">Folder holding the user's INIs, such as <c>My Games/Skyrim Special Edition</c>.</param>
    public static DataSource FromManifests(
        GameRelease release, string gameDirectory, string pluginsFile, string? winePrefix = null, string? iniDirectory = null)
    {
        var manifests = Manifests(gameDirectory, winePrefix);
        var entries = manifests.SelectMany(m => m.Entries).ToList();
        var deployed = entries.Select(e => e.DataPath).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var layers = new List<DataLayer> { DataSource.GameLayer(gameDirectory, new VortexGameMap(deployed)) };
        layers.AddRange(entries
            .GroupBy(e => e.ModRoot, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new DataLayer(
                DataLayerKind.Mod,
                g.Key,
                new ModMetadata(Path.GetFileName(g.Key)),
                new VortexModMap(g.GroupBy(e => e.LayerPath, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(f => f.Key, f => f.Last(), StringComparer.OrdinalIgnoreCase)))));
        List<string> staging = [.. manifests.Select(m => m.StagingDirectory).Distinct(StringComparer.Ordinal)];
        return new DataSource(
            release,
            layers,
            pluginsFile,
            [.. staging.SelectMany(DeploymentRoots.Of)],
            GameIniFiles.Find(release, gameDirectory, iniDirectory),
            staging is [var only] ? only : null);
    }

    // the default mod type's manifests in the data folder, game-root mod types' at the game root
    /// <summary>Whether Vortex has deployed to the game.</summary>
    public static bool HasManifests(string gameDirectory) => ManifestFiles(gameDirectory).Any();

    private static List<VortexManifest> Manifests(string gameDirectory, string? winePrefix) =>
        [.. ManifestFiles(gameDirectory).OrderBy(m => m.File, StringComparer.Ordinal).Select(m => VortexManifest.Read(m.File, m.InData, winePrefix))];

    private static IEnumerable<(string File, bool InData)> ManifestFiles(string gameDirectory) =>
        new[] { (Directory: Path.Combine(gameDirectory, "Data"), InData: true), (Directory: gameDirectory, InData: false) }
            .Where(d => Directory.Exists(d.Directory))
            .SelectMany(d => Directory.EnumerateFiles(d.Directory, VortexManifest.Pattern).Select(f => (f, d.InData)));
}
