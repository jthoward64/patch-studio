// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>A plugin's masters, then the plugin: form ids as it stores them carry their plugin's index here above the low 24 bits.</summary>
public sealed class PrevisMasters : IFormNumbers
{
    private readonly Dictionary<ModKey, uint> _index;

    /// <param name="order">The masters in order, then the plugin.</param>
    public PrevisMasters(IReadOnlyList<ModKey> order)
    {
        ArgumentNullException.ThrowIfNull(order);
        Order = order;
        _index = order.Select((m, i) => (m, (uint)i)).ToDictionary(p => p.m, p => p.Item2);
    }

    /// <summary>The masters in order, then the plugin.</summary>
    public IReadOnlyList<ModKey> Order { get; }

    /// <summary>The form id of a form.</summary>
    /// <exception cref="ArgumentException">Its plugin is not in the list.</exception>
    public uint Of(FormKey key) => _index.TryGetValue(key.ModKey, out var i)
        ? (i << 24) | key.ID
        : throw new ArgumentException($"{key} belongs to {key.ModKey}, which is not a master of the plugin", nameof(key));

    /// <summary>The form a form id names.</summary>
    /// <exception cref="ArgumentException">Its index is past the list.</exception>
    public FormKey Key(uint id) => (id >> 24) < Order.Count
        ? new FormKey(Order[(int)(id >> 24)], id & 0xFF_FFFF)
        : throw new ArgumentException($"{id:X8} names plugin {id >> 24}, past the {Order.Count} of the list", nameof(id));
}
