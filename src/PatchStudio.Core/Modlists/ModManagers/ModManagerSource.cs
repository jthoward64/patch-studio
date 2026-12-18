// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Games;

namespace PatchStudio.Core.Modlists.ModManagers;

internal static class ModManagerSource
{
    /// <summary>
    /// The game's data, then the profile's enabled mods lowest priority first, then overwrite, then any files written into a deployed data
    /// folder; a mod PatchStudio exported into is left out.
    /// </summary>
    public static DataSource Build(ModManagerProfile profile, IModManagerRules rules)
    {
        var folders = ModFolders(profile.ModsDirectory);
        var (game, written) = rules.GameLayers(profile.GameDirectory);
        var mods = new List<DataLayer>();
        var disabled = new List<DataLayer>();
        foreach (var mod in ModList.Load(profile.ModListFile))
        {
            var exact = Path.Combine(profile.ModsDirectory, mod.Name);
            var root = Directory.Exists(exact) ? exact : folders.GetValueOrDefault(mod.Name);
            if (root is not null && !rules.IgnoresFolder(Path.GetFileName(root)))
            {
                (mod.Enabled ? mods : disabled).Add(rules.ModLayer(mod.Name, root));
            }
        }
        var overwrite = new DataLayer(DataLayerKind.Overwrite, profile.OverwriteDirectory, null, rules.OverwriteMap);

        string[] managed =
        [
            .. DeploymentRoots.Of(profile.ModsDirectory),
            .. DeploymentRoots.Of(profile.OverwriteDirectory),
            .. folders.Values.Select(DeploymentRoots.LinkTarget).OfType<string>(),
            .. (profile.OtherDeploymentFolders ?? []).SelectMany(DeploymentRoots.Of),
        ];
        return new DataSource(
            profile.Release,
            [game, .. rules.Deployed(mods, overwrite), .. written is null ? Array.Empty<DataLayer>() : [written]],
            profile.PluginsFile,
            managed,
            GameIniFiles.Find(profile.Release, profile.GameDirectory, profile.IniDirectory),
            profile.ModsDirectory)
        { Disabled = disabled };
    }

    private static Dictionary<string, string> ModFolders(string modsDirectory)
    {
        var folders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(modsDirectory))
        {
            foreach (var folder in Directory.EnumerateDirectories(modsDirectory))
            {
                folders.TryAdd(Path.GetFileName(folder), folder);
            }
        }
        return folders;
    }
}
