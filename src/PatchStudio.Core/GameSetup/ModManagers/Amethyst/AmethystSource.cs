// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup.Games;
using PatchStudio.Core.GameSetup.ModManagers.Amethyst.Routing;

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst;

/// <summary>Game data from an Amethyst profile.</summary>
public static class AmethystSource
{
    /// <param name="stagingDirectory">Amethyst's staging folder for the game, named after the game.</param>
    /// <param name="profileName">The profile to read.</param>
    /// <param name="configDirectory">Amethyst's config folder; found in the usual places when null.</param>
    public static DataSource FromProfile(string stagingDirectory, string profileName, string? configDirectory = null)
    {
        var gameName = Path.GetFileName(Path.TrimEndingDirectorySeparator(stagingDirectory));
        var game = GameInfo.FromManagerName(gameName);
        var profile = Path.Combine(stagingDirectory, "profiles", profileName);
        var state = AmethystProfileState.Load(Path.Combine(profile, "profile_state.json"));
        var config = AmethystConfig.Load(gameName, configDirectory);

        var gamePath = state.GamePath ?? config.GamePath ?? throw new InvalidDataException($"No game path for Amethyst profile {profileName}");
        var mods = state.ProfileSpecificMods ? Path.Combine(profile, "mods") : Path.Combine(stagingDirectory, "mods");
        var iniDirectory = (state.ProfileIniFiles ?? config.ProfileIniFiles) ? Path.Combine(profile, "ini files")
            : config.PrefixPath is { } prefix ? game.WineMyGames(prefix)
            : null;
        return ModManagerSource.Build(
            new ModManagerProfile(
                game.Release,
                gamePath,
                mods,
                Path.Combine(profile, "modlist.txt"),
                Path.Combine(Path.GetDirectoryName(mods)!, "overwrite"),
                Path.Combine(profile, config.PluginsFileName ?? "plugins.txt"),
                iniDirectory),
            new AmethystRules(state, AmethystRouting.Load(gameName, config.Directory)));
    }
}
