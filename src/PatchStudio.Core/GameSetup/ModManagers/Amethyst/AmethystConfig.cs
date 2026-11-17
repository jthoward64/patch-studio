// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst;

/// <summary>Amethyst's settings for one game: <c>games/&lt;game&gt;/paths.json</c> in its config folder.</summary>
/// <param name="Directory">The game's config folder, when there is one.</param>
/// <param name="GamePath">The game's install folder.</param>
/// <param name="PrefixPath">The game's Proton prefix.</param>
/// <param name="PluginsFileName">The name of the profile's <c>plugins.txt</c>.</param>
/// <param name="ProfileIniFiles">Whether profiles keep their own INIs by default.</param>
internal sealed record AmethystConfig(
    string? Directory, string? GamePath, string? PrefixPath, string? PluginsFileName, bool ProfileIniFiles)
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
            root?.Text("plugins_txt_filename"),
            root?.Flag("profile_ini_files") ?? false);
    }

    private static string? Find(string gameName)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string?[] candidates =
        [
            Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } xdg ? Path.Combine(xdg, ConfigName) : null,
            Path.Combine(home, ".config", ConfigName),
            Path.Combine(home, ".var", "app", FlatpakId, "config", ConfigName),
        ];
        return candidates.FirstOrDefault(c => c is not null && System.IO.Directory.Exists(Path.Combine(c, "games", gameName)));
    }
}
