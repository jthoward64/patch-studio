// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Core.Modlists.Games;

namespace PatchStudio.Core.Modlists.Discovery;

/// <summary>An installed game.</summary>
/// <param name="Game">Which game.</param>
/// <param name="Directory">Its install folder.</param>
/// <param name="WinePrefix">The Proton prefix it runs in, off Windows.</param>
internal sealed record GameInstall(GameInfo Game, string Directory, string? WinePrefix)
{
    public string PluginsFile => WinePrefix is { } prefix ? Game.WinePluginsFile(prefix) : Game.WindowsPluginsFile();

    public string? IniDirectory => WinePrefix is { } prefix ? Game.WineMyGames(prefix)
        : OperatingSystem.IsWindows() ? Game.WindowsMyGames()
        : null;

    /// <summary>The Steam library's Proton prefixes, for a game installed in <c>&lt;library&gt;/steamapps/common</c>.</summary>
    public string? CompatDataDirectory =>
        Path.GetDirectoryName(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Directory))) is { } steamApps
            ? Path.Combine(steamApps, "compatdata")
            : null;

    /// <param name="game">Which game.</param>
    /// <param name="directory">Its install folder.</param>
    public static GameInstall At(GameInfo game, string directory)
    {
        var install = new GameInstall(game, directory, null);
        return OperatingSystem.IsWindows() || install.CompatDataDirectory is not { } compatData
            ? install
            : install with { WinePrefix = Path.Combine(compatData, game.SteamAppId.ToString(CultureInfo.InvariantCulture), "pfx") };
    }
}
