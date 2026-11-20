// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>Amethyst's settings for one game: <c>games/&lt;game&gt;/paths.json</c> in its config folder.</summary>
/// <param name="Directory">The game's config folder, when there is one.</param>
/// <param name="GamePath">The game's install folder.</param>
/// <param name="PrefixPath">The game's Proton prefix.</param>
/// <param name="ProfileIniFiles">Whether the profile keeps its own INIs.</param>
/// <param name="StagingPath">The game's staging folder, when not the default.</param>
internal sealed record AmethystConfig(
    string? Directory, string? GamePath, string? PrefixPath, bool ProfileIniFiles, string? StagingPath)
{
    private const string ConfigName = "AmethystModManager";
    private const string FlatpakId = "io.github.Amethyst.ModManager";

    /// <param name="gameName">Amethyst's name for the game.</param>
    /// <param name="configDirectory">Amethyst's config folder; found in the usual places when null.</param>
    public static AmethystConfig Load(string gameName, string? configDirectory)
    {
        var directory = (configDirectory ?? Find(gameName)) is { } config ? Path.Combine(config, "games", gameName) : null;
        using var paths = directory is null ? null : JsonElements.ParseFile(Path.Combine(directory, "paths.json"));
        var root = paths?.RootElement;
        return new AmethystConfig(
            directory,
            root?.Text("game_path"),
            root?.Text("prefix_path"),
            root?.Flag("profile_ini_files") ?? false,
            root?.Text("staging_path"));
    }

    /// <summary>The settings as a profile sees them: one other than <c>default</c> overrides the game, prefix and INI choices.</summary>
    /// <remarks>As <c>Games/base_game.py</c> <c>_apply_profile_path_overrides</c> and the per-profile <c>profile_ini_files</c> extra.</remarks>
    public AmethystConfig For(string profileName, AmethystProfileState state) =>
        profileName == "default" ? this : this with
        {
            GamePath = state.GamePath ?? GamePath,
            PrefixPath = state.PrefixPathCleared == true ? null : state.PrefixPath ?? PrefixPath,
            ProfileIniFiles = state.ProfileIniFiles ?? ProfileIniFiles,
        };

    /// <summary>The config folders that exist, in Amethyst's order of preference.</summary>
    public static IEnumerable<string> ConfigDirectories()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string?[] candidates =
        [
            Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } xdg ? Path.Combine(xdg, ConfigName) : null,
            Path.Combine(home, ".config", ConfigName),
            Path.Combine(home, ".var", "app", FlatpakId, "config", ConfigName),
        ];
        return candidates.OfType<string>().Where(System.IO.Directory.Exists).Distinct();
    }

    /// <summary>The game's staging folder, holding <c>mods</c> and <c>profiles</c> (<c>Utils/config_paths.py</c>).</summary>
    /// <param name="configDirectory">The config folder this was loaded from.</param>
    /// <param name="gameName">Amethyst's name for the game.</param>
    public string StagingDirectory(string configDirectory, string gameName) =>
        StagingPath is { Length: > 0 } staging ? staging : Path.Combine(DefaultProfilesDirectory(configDirectory), gameName);

    private static string DefaultProfilesDirectory(string configDirectory)
    {
        if (Environment.GetEnvironmentVariable("MOD_MANAGER_PROFILES_DIR") is { Length: > 0 } configured)
        {
            return configured;
        }
        var legacy = Path.Combine(configDirectory, "Profiles");
        return System.IO.Directory.Exists(legacy)
            ? legacy
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Games", "Amethyst", "Profiles");
    }

    private static string? Find(string gameName) =>
        ConfigDirectories().FirstOrDefault(c => System.IO.Directory.Exists(Path.Combine(c, "games", gameName)));
}
