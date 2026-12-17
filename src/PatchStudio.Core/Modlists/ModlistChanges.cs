// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Modlists;

/// <summary>How a modlist differs from what was read of it before.</summary>
/// <param name="Mods">Mods switched on or off, installed or removed, by name.</param>
/// <param name="ModsMoved">Whether the mods in both are in another order.</param>
/// <param name="Plugins">Active plugins added, gone or changed.</param>
/// <param name="PluginsMoved">Whether the active plugins in both load in another order.</param>
/// <param name="Files">Other files of the data folder added, gone, won by another mod, or changed since they were read, by path.</param>
public sealed record ModlistChanges(IReadOnlyList<string> Mods, bool ModsMoved, IReadOnlyList<ModKey> Plugins, bool PluginsMoved, IReadOnlyList<string> Files)
{
    public bool Any => Mods.Count > 0 || ModsMoved || Plugins.Count > 0 || PluginsMoved || Files.Count > 0;

    /// <param name="before">The modlist as read before.</param>
    /// <param name="now">The modlist as it is.</param>
    public static ModlistChanges Between(GameData before, GameData now)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(now);
        var changed = before.ChangedFiles();
        bool Same(DataFile a, DataFile b) => a.FullPath == b.FullPath && !changed.Contains(a.FullPath);

        var (layers, layersNow) = (before.Source.Layers, now.Source.Layers);
        var (mods, modsMoved) = Compare([.. layers.Select(l => l.Root)], [.. layersNow.Select(l => l.Root)]);
        var names = layers.Concat(layersNow).DistinctBy(l => l.Root).ToDictionary(l => l.Root, l => l.Name);

        var (active, activeNow) = (Active(before), Active(now));
        var (plugins, pluginsMoved) = Compare([.. active.Select(p => p.ModKey)], [.. activeNow.Select(p => p.ModKey)]);
        var files = activeNow.ToDictionary(p => p.ModKey, p => p.File!.Value);
        plugins.AddRange(active.Where(p => files.TryGetValue(p.ModKey, out var file) && !Same(p.File!.Value, file)).Select(p => p.ModKey));

        var told = plugins.Select(p => p.FileName.String).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var others = before.Loose.Files.Where(f => !now.Loose.TryGet(f.Path, out var file) || !Same(f, file))
            .Concat(now.Loose.Files.Where(f => !before.Loose.TryGet(f.Path, out _)))
            .Select(f => f.Path).Where(p => !told.Contains(p));
        return new([.. mods.Select(m => names[m])], modsMoved, plugins, pluginsMoved, [.. others.Order(StringComparer.OrdinalIgnoreCase)]);
    }

    private static List<LoadOrder.Plugin> Active(GameData data) => [.. data.LoadOrder.Active.Where(p => p.File is not null)];

    // what only one of them has, and whether what both have is in another order
    private static (List<T> Apart, bool Moved) Compare<T>(IReadOnlyList<T> before, IReadOnlyList<T> now)
    {
        var (was, has) = (before.ToHashSet(), now.ToHashSet());
        return ([.. before.Where(i => !has.Contains(i)), .. now.Where(i => !was.Contains(i))], !before.Where(has.Contains).SequenceEqual(now.Where(was.Contains)));
    }
}
