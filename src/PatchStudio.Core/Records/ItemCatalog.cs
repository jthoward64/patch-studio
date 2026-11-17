// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>Every armor and weapon in a load order, at the plugin that wins it.</summary>
public sealed class ItemCatalog
{
    private ItemCatalog(IReadOnlyList<ItemRecord> items, IReadOnlyList<UnreadablePlugin> unreadable)
    {
        Items = items;
        Unreadable = unreadable;
    }

    public IReadOnlyList<ItemRecord> Items { get; }

    /// <summary>Active plugins whose records could not be read; their items are missing.</summary>
    public IReadOnlyList<UnreadablePlugin> Unreadable { get; }

    public static ItemCatalog Read(GameData data)
    {
        var reader = new PluginReader(data);
        var types = ItemTypes.For(data.Source.Release);
        var plugins = data.LoadOrder.Active.Select(p => p.ModKey).ToList();
        var perPlugin = new IReadOnlyList<ItemRecord>?[plugins.Count];
        var errors = new Exception?[plugins.Count];
        Parallel.For(0, plugins.Count, i => perPlugin[i] = Untrusted.Try(() => ReadPlugin(reader, plugins[i], types), out errors[i]));

        var winners = new Dictionary<FormKey, ItemRecord>();
        foreach (var record in perPlugin.OfType<IReadOnlyList<ItemRecord>>().SelectMany(r => r))
        {
            winners[record.FormKey] = record;
        }
        return new ItemCatalog(
            [.. winners.Values],
            [.. plugins.Zip(errors).Where(p => p.Second is not null).Select(p => new UnreadablePlugin(p.First, p.Second!))]);
    }

    private static List<ItemRecord> ReadPlugin(PluginReader reader, ModKey plugin, IReadOnlyList<(ItemKind Kind, Type Getter)> types)
    {
        using var mod = reader.Open(plugin);
        return
        [
            .. types.SelectMany(t => mod.EnumerateMajorRecords(t.Getter).Select(r =>
                new ItemRecord(r.FormKey, r.EditorID, (r as INamedGetter)?.Name, t.Kind, plugin))),
        ];
    }
}
