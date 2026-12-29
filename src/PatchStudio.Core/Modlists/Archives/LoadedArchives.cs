// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Archives;
using Noggog;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Modlists.LoadOrder;

namespace PatchStudio.Core.Modlists.Archives;

/// <summary>Which archives the game loads, lowest priority first.</summary>
internal static class LoadedArchives
{
    // the game opens it only with bNVFlexEnable on, which is off by default
    private const string Flex = "Fallout4 - Nvflex.ba2";

    /// <returns>Archives listed in the game's INIs, then each active plugin's archives in load order.</returns>
    public static List<DataFile> Select(DataSource source, DataFileIndex loose, PluginLoadOrder order)
    {
        var extension = Archive.GetExtension(source.Release);
        var available = loose.Files
            .Where(f => !f.Path.Contains('/', StringComparison.Ordinal) && f.Path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(f => f.Path, StringComparer.OrdinalIgnoreCase);
        var byPlugin = available.Values.SelectMany(f => ArchiveNames.Plugins(f.Path).Select(plugin => (plugin, f)))
            .ToLookup(p => p.plugin, p => p.f, StringComparer.OrdinalIgnoreCase);

        var fromIni = IniArchives(source).Where(available.ContainsKey).Select(name => available[name]);
        var fromPlugins = order.Active.SelectMany(plugin => byPlugin[plugin.ModKey.Name]
            .Where(a => Archive.IsApplicable(source.Release, plugin.ModKey, new FileName(a.Path)))
            .Where(a => !a.Path.Equals(Flex, StringComparison.OrdinalIgnoreCase))
            .OrderBy(a => ArchiveNames.Suffix(a.Path, plugin.ModKey.Name), ArchiveSuffixOrder.Instance));
        return [.. fromIni.Concat(fromPlugins).DistinctBy(a => a.Path, StringComparer.OrdinalIgnoreCase)];
    }

    // FO4 lists its vanilla archives, textures included, under keys Mutagen does not read; the order between keys is unverified
    private static IEnumerable<string> IniArchives(DataSource source)
    {
        var ini = BethesdaIni.Load(source.IniFiles);
        string[] keys = source.Release == GameRelease.Fallout4
            ? ["sResourceStartUpArchiveList", "sResourceIndexFileList", "sResourceArchiveList", "sResourceArchiveList2"]
            : ["sResourceArchiveList", "sResourceArchiveList2"];
        return keys.SelectMany(k => ini.GetList("Archive/" + k));
    }
}
