// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers;

/// <summary>How one mod manager turns its mod folders into data.</summary>
internal interface IModManagerRules
{
    IDataPathMap OverwriteMap { get; }

    /// <summary>The game's own files, below every mod, and any written into its data folder since a deploy, above overwrite.</summary>
    /// <param name="gameDirectory">The game's install folder.</param>
    (DataLayer Game, DataLayer? Written) GameLayers(string gameDirectory) => (DataSource.GameLayer(gameDirectory, IdentityMap.Instance), null);

    bool IgnoresFolder(string folderName);

    /// <param name="modName">The mod's name in the modlist.</param>
    /// <param name="modRoot">The mod's folder.</param>
    DataLayer ModLayer(string modName, string modRoot);

    /// <summary>The mods and overwrite in the order they reach the data folder, lowest priority first.</summary>
    /// <param name="mods">Lowest priority first.</param>
    /// <param name="overwrite">The overwrite folder.</param>
    IEnumerable<DataLayer> Deployed(IReadOnlyList<DataLayer> mods, DataLayer overwrite) => [.. mods, overwrite];
}
