// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup;

/// <summary>Where a game setup's data comes from.</summary>
/// <param name="Layers">Lowest priority first: the game's <c>Data</c>, mods, then overwrite.</param>
/// <param name="PluginsFile">The <c>plugins.txt</c> giving the load order.</param>
/// <param name="ManagedRoots">Folders a mod manager deploys from; symlinks into them are deployed copies, not data of their own.</param>
public sealed partial record DataSource(IReadOnlyList<DataLayer> Layers, string PluginsFile, IReadOnlyList<string> ManagedRoots)
{
    /// <summary>The game's own <c>Data</c> folder, including whatever a mod manager deployed into it.</summary>
    public static DataSource FromGameData(string gameDirectory, string pluginsFile) =>
        new([GameLayer(gameDirectory, IdentityMap.Instance)], pluginsFile, []);

    private static DataLayer GameLayer(string gameDirectory, IDataPathMap map) =>
        new(DataLayerKind.Game, Path.Combine(gameDirectory, "Data"), null, map);

    private static DataSource FromModManager(
        string gameDirectory, string modsDirectory, string modListFile, string overwriteDirectory, string pluginsFile, IModManagerRules rules)
    {
        var folders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(modsDirectory))
        {
            foreach (var folder in Directory.EnumerateDirectories(modsDirectory))
            {
                folders.TryAdd(Path.GetFileName(folder), folder);
            }
        }

        var layers = new List<DataLayer> { GameLayer(gameDirectory, IdentityMap.Instance) };
        var managed = new List<string>();
        managed.AddRange(Spellings(modsDirectory));
        managed.AddRange(Spellings(overwriteDirectory));
        foreach (var mod in ModList.Load(modListFile))
        {
            var exact = Path.Combine(modsDirectory, mod.Name);
            var root = Directory.Exists(exact) ? exact : folders.GetValueOrDefault(mod.Name);
            if (!mod.Enabled || root is null || rules.IgnoresFolder(Path.GetFileName(root)))
            {
                continue;
            }
            layers.Add(new DataLayer(DataLayerKind.Mod, root, rules.Metadata(mod.Name, root), rules.ModMap(mod.Name)));
            if (Directory.ResolveLinkTarget(root, returnFinalTarget: true) is { } target)
            {
                managed.Add(Path.TrimEndingDirectorySeparator(target.FullName));
            }
        }
        layers.Add(new DataLayer(DataLayerKind.Overwrite, overwriteDirectory, null, rules.OverwriteMap));
        return new DataSource(layers, pluginsFile, managed);
    }

    // a deployed link may name a folder through a symlink or through its target
    private static IEnumerable<string> Spellings(string directory)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        yield return full;
        if (Directory.Exists(full) && Directory.ResolveLinkTarget(full, returnFinalTarget: true) is { } target)
        {
            yield return Path.TrimEndingDirectorySeparator(target.FullName);
        }
    }

    /// <summary>How one mod manager turns its mod folders into data.</summary>
    private interface IModManagerRules
    {
        IDataPathMap OverwriteMap { get; }

        bool IgnoresFolder(string folderName);

        ModMetadata Metadata(string modName, string modRoot);

        IDataPathMap ModMap(string modName);
    }
}
