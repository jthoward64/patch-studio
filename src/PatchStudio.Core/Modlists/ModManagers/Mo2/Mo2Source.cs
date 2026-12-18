// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers.Mo2;

/// <summary>Game data from a Mod Organizer 2 profile.</summary>
public static class Mo2Source
{
    /// <param name="iniPath">The instance's <c>ModOrganizer.ini</c>.</param>
    /// <param name="profileName">The profile to read.</param>
    public static DataSource FromInstance(string iniPath, string profileName)
    {
        var instance = Mo2Instance.Load(iniPath);
        var profile = Path.Combine(instance.ProfilesDirectory, profileName);
        var source = ModManagerSource.Build(
            new ModManagerProfile(
                instance.Game.Release,
                instance.GameDirectory,
                instance.ModsDirectory,
                Path.Combine(profile, "modlist.txt"),
                instance.OverwriteDirectory,
                Path.Combine(profile, "plugins.txt"),
                IniDirectory(instance, profile)),
            new Mo2Rules(instance.SkipSuffixes, instance.SkipDirectories));
        return source with { EditScripts = EditScriptsFolder.Beside(instance.Executables, instance.Game.Release), Executables = instance.Executables };
    }

    // profile INIs when the profile's settings.ini has LocalSettings, else the user's My Games
    private static string? IniDirectory(Mo2Instance instance, string profile)
    {
        var settings = Path.Combine(profile, "settings.ini");
        if (File.Exists(settings) && string.Equals(QtIni.Load(settings).Get("General/LocalSettings"), "true", StringComparison.OrdinalIgnoreCase))
        {
            return profile;
        }
        return instance.WinePrefix is { } prefix ? instance.Game.WineMyGames(prefix)
            : OperatingSystem.IsWindows() ? instance.Game.WindowsMyGames()
            : null;
    }
}
