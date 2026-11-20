// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Modlists.ModManagers;

/// <summary>The folders of a Mod Organizer 2 style profile, which managers locate differently.</summary>
/// <param name="Release">The game.</param>
/// <param name="GameDirectory">The game's install folder.</param>
/// <param name="ModsDirectory">The folder holding one folder per mod.</param>
/// <param name="ModListFile">The profile's <c>modlist.txt</c>.</param>
/// <param name="OverwriteDirectory">Where tools' output goes, above every mod.</param>
/// <param name="PluginsFile">The profile's <c>plugins.txt</c>.</param>
/// <param name="IniDirectory">Folder holding the user's INIs, when known.</param>
/// <param name="OtherDeploymentFolders">Mod and overwrite folders of the manager's other profiles, which it may have deployed from instead.</param>
internal sealed record ModManagerProfile(
    GameRelease Release,
    string GameDirectory,
    string ModsDirectory,
    string ModListFile,
    string OverwriteDirectory,
    string PluginsFile,
    string? IniDirectory,
    IReadOnlyList<string>? OtherDeploymentFolders = null);
