// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>Form ids as a plugin stores them: the index of their plugin in its masters, then itself, above the low 24 bits.</summary>
/// <param name="order">The plugin's masters in order, then the plugin.</param>
internal sealed class MasterIndices(IReadOnlyList<ModKey> order)
{
    private readonly Dictionary<ModKey, uint> _index = order.Select((m, i) => (m, (uint)i)).ToDictionary(p => p.m, p => p.Item2);

    /// <exception cref="ArgumentException">Its plugin is not in the list.</exception>
    public uint Of(FormKey key) => _index.TryGetValue(key.ModKey, out var i)
        ? (i << 24) | key.ID
        : throw new ArgumentException($"{key} belongs to {key.ModKey}, which is not a master of the plugin", nameof(key));
}
