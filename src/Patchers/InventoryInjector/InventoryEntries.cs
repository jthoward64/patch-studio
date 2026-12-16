// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.SkyUIEntry;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>Each record's menu entry, read once while its context lives and again once it changes.</summary>
/// <param name="modlist">The modlist records are read through.</param>
internal sealed class InventoryEntries(IModlistContext modlist)
{
    private readonly ConditionalWeakTable<IRecordContext, Reading> _seen = [];

    /// <summary>The entry the menu shows for the record; null for one that is no armor or weapon.</summary>
    public InventoryEntry? Of(IRecordContext record)
    {
        var changes = record.Changes;
        if (_seen.TryGetValue(record, out var kept) && kept.Changes == changes)
        {
            return kept.Entry;
        }
        var reading = new Reading(changes, InventoryEntry.Of(EffectiveContext.From(record, modlist)));
        _seen.AddOrUpdate(record, reading);
        return reading.Entry;
    }

    private sealed record Reading(int Changes, InventoryEntry? Entry);
}
