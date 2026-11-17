// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Modlists.ModManagers.Vortex;

namespace PatchStudio.Core.Modlists.Sources;

/// <param name="Release">The game.</param>
/// <param name="GameDirectory">The game's install folder.</param>
/// <param name="PluginsFile">The <c>plugins.txt</c> giving the load order.</param>
/// <param name="WinePrefix">Prefix Vortex runs in, to resolve the Windows paths its manifests record.</param>
/// <param name="IniDirectory">Folder holding the user's INIs.</param>
public sealed record VortexDeployment(
    GameRelease Release, string GameDirectory, string PluginsFile, string? WinePrefix = null, string? IniDirectory = null) : ModlistSource
{
    public override DataSource Open() => VortexSource.FromManifests(Release, GameDirectory, PluginsFile, WinePrefix, IniDirectory);

    public override GameRelease? ReadGame() => Release;
}
