// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Modlists.Sources;

/// <param name="Release">The game.</param>
/// <param name="GameDirectory">The game's install folder.</param>
/// <param name="PluginsFile">The <c>plugins.txt</c> giving the load order.</param>
/// <param name="IniDirectory">Folder holding the user's INIs.</param>
public sealed record GameDataFolder(GameRelease Release, string GameDirectory, string PluginsFile, string? IniDirectory = null) : ModlistSource
{
    public override DataSource Open() => DataSource.FromGameData(Release, GameDirectory, PluginsFile, IniDirectory);

    public override GameRelease? ReadGame() => Release;
}
