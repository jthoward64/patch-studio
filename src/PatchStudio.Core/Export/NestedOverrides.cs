// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Export;

/// <summary>Overrides records that sit inside others for one write, opening each plugin overridden once.</summary>
/// <param name="mutator">The game's record shapes.</param>
/// <param name="patch">The plugin written.</param>
/// <param name="open">Opens a plugin of the load order.</param>
internal sealed class NestedOverrides(IRecordMutator mutator, IMod patch, Func<ModKey, IModDisposeGetter> open) : IDisposable
{
    // an override is a copy, so a plugin can close once its records are taken; this many stay open at once
    private const int Open = 32;

    private readonly Dictionary<ModKey, (IModDisposeGetter Plugin, Func<FormKey, Type, IMajorRecord> Override)> _winners = [];

    /// <param name="winner">The plugin whose version is overridden.</param>
    /// <param name="key">The record.</param>
    /// <param name="getter">The record's getter type.</param>
    public IMajorRecord Of(ModKey winner, FormKey key, Type getter)
    {
        if (!_winners.TryGetValue(winner, out var from))
        {
            if (_winners.Count >= Open)
            {
                Dispose();
            }
            var plugin = open(winner);
            _winners[winner] = from = (plugin, mutator.NestedOverrides(patch, plugin));
        }
        return from.Override(key, getter);
    }

    public void Dispose()
    {
        foreach (var (plugin, _) in _winners.Values)
        {
            plugin.Dispose();
        }
        _winners.Clear();
    }
}
