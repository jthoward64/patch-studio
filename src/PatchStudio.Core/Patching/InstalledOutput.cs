// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Patching;

/// <summary>A copy of the project's exported plugin installed in the modlist; the project stands in for it, so its mod is left out of what the
/// project edits.</summary>
/// <param name="Mod">The mod installing it.</param>
/// <param name="Plugins">Its plugins, in load order.</param>
/// <param name="After">The active plugins loading after it, which win over it in game.</param>
public sealed record InstalledOutput(string Mod, IReadOnlyList<ModKey> Plugins, IReadOnlyList<ModKey> After)
{
    /// <summary>The installed copy of the plugin the project's Plugin export writes under the name; null when no active plugin of that name
    /// carries the project's stamp or no mod installs it.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="name">The name the export writes under, as <see cref="Projects.Project.OutputName"/> gives it.</param>
    /// <param name="project">The project's <see cref="Projects.Project.Id"/>.</param>
    public static InstalledOutput? Find(GameData data, string name, Guid project)
    {
        List<ModKey> active = [.. data.LoadOrder.Active.Select(p => p.ModKey)];
        var reader = new PluginReader(data);
        var game = KnownGames.For(data.Source.Release);
        var plugins = active.Where(p => IsPart(p, name) && Stamped(reader, game, p, project)).ToList();
        if (plugins.Count == 0 || !data.TryGet(plugins[0].FileName, out var file) || file.Source.Value is not DataFile { Layer.Mod: { } mod })
        {
            return null;
        }
        var last = active.IndexOf(plugins[^1]);
        return new InstalledOutput(mod.Name, plugins, [.. active.Skip(last + 1).Where(p => !IsPart(p, name))]);
    }

    private static bool Stamped(PluginReader reader, IGame game, ModKey plugin, Guid project)
    {
        using var mod = reader.Open(plugin);
        return ProjectStamp.Names(game.HeaderDescription(mod), project);
    }

    // the export's first part is the name itself, the others the name and their number from 2
    private static bool IsPart(ModKey plugin, string name) =>
        plugin.Type == ModType.Plugin
        && (plugin.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
            || (plugin.Name.Length > name.Length + 1 && plugin.Name.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(plugin.Name.AsSpan(name.Length + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var part) && part >= 2));
}

/// <summary>Plugins loading after the installed copy of the project's plugin, which win over it in game where they change the same records.</summary>
/// <param name="Plugin">The installed copy's first plugin.</param>
/// <param name="After">The plugins after it.</param>
public sealed record PluginsAfterProject(ModKey Plugin, IReadOnlyList<ModKey> After) : Problem;
