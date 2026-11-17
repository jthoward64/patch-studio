// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.GameSetup.Games;

/// <summary>What PatchStudio knows about a supported game.</summary>
/// <param name="Release">The game.</param>
/// <param name="ManagerName">The name Mod Organizer 2 and Amethyst give the game.</param>
/// <param name="MyGamesFolder">Its folder under <c>Documents/My Games</c>.</param>
/// <param name="IniName">The base name of its INI files.</param>
internal sealed record GameInfo(GameRelease Release, string ManagerName, string MyGamesFolder, string IniName)
{
    private static readonly GameInfo[] Supported =
    [
        new(GameRelease.SkyrimSE, "Skyrim Special Edition", "Skyrim Special Edition", "Skyrim"),
        new(GameRelease.Fallout4, "Fallout 4", "Fallout4", "Fallout4"),
    ];

    public static GameInfo Of(GameRelease release) =>
        Supported.FirstOrDefault(g => g.Release == release) ?? throw new NotSupportedException($"Unsupported game: {release}");

    public static GameInfo FromManagerName(string name) =>
        Supported.FirstOrDefault(g => g.ManagerName == name) ?? throw new NotSupportedException($"Unsupported game: {name}");

    /// <summary>The game's <c>My Games</c> folder inside a Proton prefix.</summary>
    public string WineMyGames(string winePrefix) =>
        Path.Combine(winePrefix, "drive_c", "users", "steamuser", "Documents", "My Games", MyGamesFolder);

    /// <summary>The game's <c>My Games</c> folder on Windows.</summary>
    public string WindowsMyGames() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", MyGamesFolder);
}
