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

    ModMetadata Metadata(string modName, string modRoot);

    IDataPathMap ModMap(string modName);
}
