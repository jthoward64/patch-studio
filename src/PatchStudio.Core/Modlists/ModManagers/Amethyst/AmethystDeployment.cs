// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>
/// A game folder as Amethyst leaves it while mods are deployed: the game's own files moved aside to <c>Data_Core</c> and a new
/// <c>Data</c> of links to them and to the mods, marked with <c>.mm_deployed</c> (<c>Utils/deployment/standard.py</c> <c>move_to_core</c>).
/// </summary>
internal static class AmethystDeployment
{
    public const string Marker = ".mm_deployed";

    /// <returns>The game's own files, and those written into its data folder since the deploy; the data folder alone when not deployed.</returns>
    public static (DataLayer Game, DataLayer? Written) Layers(string gameDirectory)
    {
        var data = Path.Combine(gameDirectory, "Data");
        var core = Path.Combine(gameDirectory, "Data_Core");
        return File.Exists(Path.Combine(data, Marker)) && Directory.Exists(core)
            ? (new DataLayer(DataLayerKind.Game, core, null, IdentityMap.Instance), new DataLayer(DataLayerKind.Game, data, null, new AmethystWrittenFiles(data)))
            : (DataSource.GameLayer(gameDirectory, IdentityMap.Instance), null);
    }
}
