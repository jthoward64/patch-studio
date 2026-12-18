// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Modlists.ModManagers.Amethyst.Routing;

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>Game data from an Amethyst profile.</summary>
public static class AmethystSource
{
    /// <summary>The folders Amethyst keeps its settings and tools in on this computer.</summary>
    public static IEnumerable<string> ConfigDirectories() => AmethystConfig.ConfigDirectories();

    /// <param name="stagingDirectory">Amethyst's staging folder for the game, named after the game.</param>
    /// <param name="profileName">The profile to read.</param>
    /// <param name="configDirectory">Amethyst's config folder; found in the usual places when null.</param>
    public static DataSource FromProfile(string stagingDirectory, string profileName, string? configDirectory = null)
    {
        var gameName = Path.GetFileName(Path.TrimEndingDirectorySeparator(stagingDirectory));
        var game = GameInfo.FromManagerName(gameName);
        var profile = Path.Combine(stagingDirectory, "profiles", profileName);
        var state = AmethystProfileState.Load(Path.Combine(profile, "profile_state.json"));
        var config = AmethystConfig.Load(gameName, configDirectory).For(profileName, state);

        var gamePath = config.GamePath ?? throw new ProblemException(new NoGamePath(profileName));
        var mods = state.ProfileSpecificMods ? Path.Combine(profile, "mods") : Path.Combine(stagingDirectory, "mods");
        var iniDirectory = config.ProfileIniFiles ? Path.Combine(profile, "ini files")
            : config.PrefixPath is { } prefix ? game.WineMyGames(prefix)
            : null;
        return ModManagerSource.Build(
            new ModManagerProfile(
                game.Release,
                gamePath,
                mods,
                Pinned("MODLIST_FILE") ?? Path.Combine(profile, "modlist.txt"),
                Path.Combine(Path.GetDirectoryName(mods)!, "overwrite"),
                Pinned("PLUGINS_FILE") ?? Path.Combine(profile, "plugins.txt"),
                iniDirectory,
                DeploymentFolders(stagingDirectory)),
            new AmethystRules(state, AmethystRouting.Load(gameName, config.Directory), AmethystBlacklist.Load(config.Directory))) with
        {
            EditScripts = EditScriptsFolder.InAmethyst(stagingDirectory, game.Release),
            Executables = state.Executables,
        };
    }

    // a profile file pinned to a copy for mesh shape compares
    private static string? Pinned(string variable) => Environment.GetEnvironmentVariable(variable) is { Length: > 0 } path ? path : null;

    // any profile may be the one deployed, from the shared folders or its own
    private static string[] DeploymentFolders(string stagingDirectory)
    {
        var profiles = Path.Combine(stagingDirectory, "profiles");
        var roots = Directory.Exists(profiles) ? Directory.EnumerateDirectories(profiles).Prepend(stagingDirectory) : [stagingDirectory];
        return [.. roots.SelectMany(r => new[] { Path.Combine(r, "mods"), Path.Combine(r, "overwrite") }).Where(Directory.Exists)];
    }
}
