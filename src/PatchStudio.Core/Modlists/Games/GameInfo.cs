// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists.ModManagers;

namespace PatchStudio.Core.Modlists.Games;

/// <summary>What PatchStudio knows about a supported game.</summary>
/// <param name="Release">The game.</param>
/// <param name="ManagerName">The name Mod Organizer 2 and Amethyst give the game.</param>
/// <param name="UserFolder">Its folder under <c>Documents/My Games</c> and <c>AppData/Local</c>.</param>
/// <param name="IniName">The base name of its INI files.</param>
/// <param name="SteamAppId">Its Steam app, which names its Proton prefix.</param>
/// <param name="Executable">The file name of its executable in the game folder.</param>
/// <param name="Extender">Its script extender.</param>
/// <param name="ExtenderLayout">Where its script extender's plugins keep their version data.</param>
internal sealed record GameInfo(GameRelease Release, string ManagerName, string UserFolder, string IniName, uint SteamAppId, string Executable,
    ScriptExtender Extender, ExtenderLayout ExtenderLayout)
{
    public static IReadOnlyList<GameInfo> All { get; } =
    [
        new(GameRelease.SkyrimSE, "Skyrim Special Edition", "Skyrim Special Edition", "Skyrim", 489830, "SkyrimSE.exe",
            new("SKSE", "skse64_loader.exe", "skse64_", "SKSE/Plugins", ["versionlib", "version"]), ExtenderLayout.Skse),
        new(GameRelease.Fallout4, "Fallout 4", "Fallout4", "Fallout4", 377160, "Fallout4.exe",
            new("F4SE", "f4se_loader.exe", "f4se_", "F4SE/Plugins", ["version"]), ExtenderLayout.F4se),
    ];

    public static GameInfo Of(GameRelease release) =>
        All.FirstOrDefault(g => g.Release == release) ?? throw new NotSupportedException($"Unsupported game: {release}");

    public static GameInfo FromManagerName(string name) =>
        All.FirstOrDefault(g => g.ManagerName == name) ?? throw new ProblemException(new UnsupportedGame(name));

    /// <summary>The game's <c>My Games</c> folder inside a Proton prefix.</summary>
    public string WineMyGames(string winePrefix) =>
        Path.Combine(WineUser(winePrefix), "Documents", "My Games", UserFolder);

    /// <summary>The game's <c>My Games</c> folder on Windows.</summary>
    public string WindowsMyGames() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", UserFolder);

    /// <summary>The game's <c>plugins.txt</c> inside a Proton prefix.</summary>
    public string WinePluginsFile(string winePrefix) =>
        Path.Combine(WineUser(winePrefix), "AppData", "Local", UserFolder, "plugins.txt");

    /// <summary>The game's <c>plugins.txt</c> on Windows.</summary>
    public string WindowsPluginsFile() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), UserFolder, "plugins.txt");

    private static string WineUser(string winePrefix) => Path.Combine(winePrefix, "drive_c", "users", "steamuser");
}
