// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Core.Modlists;

/// <summary>A modlist's data read once, so the effect of excluding mods shows without reading it again.</summary>
public sealed class ModlistContents
{
    private readonly DataFileIndex _index;

    private ModlistContents(DataSource source, DataFileIndex index, PluginLoadOrder loadOrder)
    {
        Source = source;
        _index = index;
        LoadOrder = loadOrder;
    }

    /// <summary>Every mod, none excluded.</summary>
    public DataSource Source { get; }

    /// <summary>The load order with no mods excluded.</summary>
    public PluginLoadOrder LoadOrder { get; }

    public static ModlistContents Load(ModlistSource source)
    {
        var data = source.Open();
        var index = DataFileIndex.Build(data);
        return new ModlistContents(data, index, PluginLoadOrder.Build(data, index));
    }

    /// <returns>The plugins that load without the exclusions and do not with them.</returns>
    public IReadOnlyList<Plugin> DroppedBy(IReadOnlyCollection<string> excludedMods)
    {
        var excluded = Source.Excluding(excludedMods);
        var order = PluginLoadOrder.Build(excluded, _index.ForLayersOf(excluded));
        var droppedAnyway = LoadOrder.Dropped.Select(p => p.ModKey).ToHashSet();
        return [.. order.Dropped.Where(p => !droppedAnyway.Contains(p.ModKey))];
    }
}
