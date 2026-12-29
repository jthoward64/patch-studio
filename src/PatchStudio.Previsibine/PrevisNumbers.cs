// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>Numbers a run's forms: a form id carries its plugin's place in a list above the low 24 bits.</summary>
public sealed class PrevisNumbers : IFormNumbers
{
    /// <summary>Added to the low 24 bits of a form that has no number.</summary>
    internal const uint Unnamed = 0xFF00_0000;

    /// <summary>The most plugins that can have numbers; tomes use the top bytes past them.</summary>
    public const int Most = 0xFD;

    private readonly Dictionary<ModKey, uint> _index;

    /// <param name="order">The plugins in load order.</param>
    public PrevisNumbers(IReadOnlyList<ModKey> order)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(order.Count, Most, nameof(order));
        Order = order;
        _index = order.Select((m, i) => (m, (uint)i)).ToDictionary(p => p.m, p => p.Item2);
    }

    /// <summary>The plugins in load order.</summary>
    public IReadOnlyList<ModKey> Order { get; }

    /// <summary>The form id of a form.</summary>
    /// <exception cref="ArgumentException">Its plugin is not in the list.</exception>
    public uint Of(FormKey key) => _index.TryGetValue(key.ModKey, out var i)
        ? (i << 24) | key.ID
        : throw new ArgumentException($"{key} belongs to {key.ModKey}, which is not in the list", nameof(key));

    /// <summary>The form id of a form that is only read, one without a number when its plugin is not in the list; 0 for null.</summary>
    public uint Read(FormKey key) => key.IsNull ? 0 : _index.TryGetValue(key.ModKey, out var i) ? (i << 24) | key.ID : Unnamed | key.ID;

    uint IFormNumbers.Reference(FormKey key, bool combinable) => Read(key);

    /// <summary>The form a form id names.</summary>
    /// <exception cref="ArgumentException">Its index is past the list.</exception>
    public FormKey Key(uint id) => (id >> 24) < Order.Count
        ? new FormKey(Order[(int)(id >> 24)], id & 0xFF_FFFF)
        : throw new ArgumentException($"{id:X8} names plugin {id >> 24}, past the {Order.Count} of the list", nameof(id));
}
