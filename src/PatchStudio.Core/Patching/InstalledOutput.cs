// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Export;
using Mutagen.Bethesda.Plugins.Binary.Headers;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.LoadOrder;

namespace PatchStudio.Core.Patching;

/// <summary>The project's export installed in the modlist; the project stands in for it, so its mods are left out of what the project edits.</summary>
/// <param name="Mods">The mods holding it: one for each place the project was exported to.</param>
/// <param name="Plugins">Its active plugins, in load order; none when it has no plugin.</param>
/// <param name="After">The active plugins loading after them, which win over it in game.</param>
public sealed record InstalledOutput(IReadOnlyList<string> Mods, IReadOnlyList<ModKey> Plugins, IReadOnlyList<ModKey> After)
{
    /// <summary>The folder of the mod that holds built files; null for none.</summary>
    public string? Built { get; init; }

    /// <summary>The mods whose export marker names the project, and those installing an active plugin of the name with the project's stamp; null when
    /// there is neither.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="name">The name the export writes under, as <see cref="Projects.Project.OutputName"/> gives it.</param>
    /// <param name="project">The project's <see cref="Projects.Project.Id"/>.</param>
    public static InstalledOutput? Find(GameData data, string name, Guid project)
    {
        List<Plugin> active = [.. data.LoadOrder.Active];
        var plugins = active.Where(p => IsPart(p.ModKey, name) && Stamped(p, data.Source.Release, project) && ModOf(data, p.ModKey) is not null).Select(p => p.ModKey).ToList();
        List<string> mods =
        [
            .. plugins.Select(p => ModOf(data, p)!)
                .Concat(data.Source.Mods.Where(m => ExportedMods.ProjectOf(m.Root) == project).Select(m => m.Name))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
        if (mods.Count == 0)
        {
            return null;
        }
        var after = plugins.Count == 0 ? [] : active.Skip(active.FindIndex(p => p.ModKey == plugins[^1]) + 1).Select(p => p.ModKey).Where(p => !IsPart(p, name));
        return new InstalledOutput(mods, plugins, [.. after])
        {
            Built = data.Source.Mods.FirstOrDefault(m => mods.Contains(m.Name, StringComparer.OrdinalIgnoreCase) && File.Exists(Path.Combine(m.Root, BuiltMod.Record)))?.Root,
        };
    }

    private static string? ModOf(GameData data, ModKey plugin) =>
        data.TryGet(plugin.FileName, out var file) && file.Source.Value is DataFile { Layer.Mod: { } mod } ? mod.Name : null;

    private static bool Stamped(Plugin plugin, GameRelease release, Guid project) =>
        plugin.File is { } file && ProjectStamp.Names(Untrusted.Try(() => DescriptionOf(new ModPath(plugin.ModKey, file.FullPath), release)), project);

    // the header's description alone, read from the plugin's file
    private static string? DescriptionOf(ModPath path, GameRelease release) =>
        ModHeaderFrame.FromPath(path, release).Where(s => s.RecordType == Description).Select(s => s.AsString(Mutagen.Bethesda.Strings.DI.MutagenEncoding._1252)).FirstOrDefault();

    private static readonly RecordType Description = new("SNAM");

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
public sealed record PluginsAfterProject(ModKey Plugin, IReadOnlyList<ModKey> After) : Problem
{
    public bool Equals(PluginsAfterProject? other) => base.Equals(other) && Plugin == other.Plugin && After.SequenceEqual(other.After);

    public override int GetHashCode() => HashCode.Combine(Plugin, After.Count);
}
