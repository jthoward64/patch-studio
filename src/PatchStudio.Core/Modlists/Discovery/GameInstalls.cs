// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Installs;
using PatchStudio.Core.Modlists.Games;

namespace PatchStudio.Core.Modlists.Discovery;

internal static class GameInstalls
{
    /// <returns>Every supported game Steam, GOG or Xbox installed.</returns>
    public static IReadOnlyList<GameInstall> Find()
    {
        var locator = new GameLocator();
        return
        [
            .. GameInfo.All.SelectMany(game =>
                (Untrusted.Try(() => locator.GetAllGameDirectories(game.Release).Select(d => d.Path).ToList()) ?? [])
                    .Distinct(StringComparer.Ordinal)
                    .Select(directory => GameInstall.At(game, directory))),
        ];
    }
}
