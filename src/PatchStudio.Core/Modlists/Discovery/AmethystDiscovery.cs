// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Modlists.ModManagers.Amethyst;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Core.Modlists.Discovery;

internal static class AmethystDiscovery
{
    /// <param name="configDirectories">Amethyst config folders.</param>
    public static IEnumerable<Modlist> Find(IEnumerable<string> configDirectories) =>
        from config in configDirectories
        from game in GameInfo.All
        where Directory.Exists(Path.Combine(config, "games", game.ManagerName))
        let settings = Untrusted.Try(() => AmethystConfig.Load(game.ManagerName, config))
        where settings is not null
        let staging = settings.StagingDirectory(config, game.ManagerName)
        from profile in ProfileFolders.In(Path.Combine(staging, "profiles"))
        select Modlist.Discovered(profile, new AmethystProfile(staging, profile, config));
}
