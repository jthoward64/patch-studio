// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers.Vortex;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Core.Modlists.Discovery;

internal static class GameInstallDiscovery
{
    /// <returns>Each install's own data folder, and Vortex's deployment to it when there is one.</returns>
    public static IEnumerable<Modlist> Find(IEnumerable<GameInstall> installs)
    {
        foreach (var install in installs)
        {
            var name = install.Game.ManagerName;
            yield return Modlist.Discovered(
                name, new GameDataFolder(install.Game.Release, install.Directory, install.PluginsFile, install.IniDirectory));
            if (VortexSource.HasManifests(install.Directory))
            {
                yield return Modlist.Discovered(
                    $"{name} (Vortex)",
                    new VortexDeployment(install.Game.Release, install.Directory, install.PluginsFile, install.WinePrefix, install.IniDirectory));
            }
        }
    }
}
