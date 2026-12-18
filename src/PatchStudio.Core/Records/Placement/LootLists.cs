// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Records.Placement;

/// <param name="List">The leveled list.</param>
/// <param name="EditorId">Its editor ID.</param>
/// <param name="Mods">How many plugins besides its own add entries to it.</param>
public sealed record LootList(FormKey List, string? EditorId, int Mods);

/// <summary>The broad leveled lists items of a type are handed out from: those holding lists that hold them, the most fed by mods first.</summary>
public static class LootLists
{
    /// <param name="records">The modlist's records.</param>
    /// <param name="kind">The items' type.</param>
    public static IReadOnlyList<LootList> Of(RecordResolver records, RecordKind kind)
    {
        ArgumentNullException.ThrowIfNull(records);
        if (records.FindKind("LeveledItem") is not { } listKind)
        {
            return [];
        }
        var items = records.Catalog(kind);
        var contents = records.Records(listKind, records.Catalog(listKind).Records)
            .Where(l => !DevHolders.Is(l.Value.EditorID ?? ""))
            .ToDictionary(l => l.Key, l => (l.Value.EditorID, Entries: RecordReaders.Of(l.Value).Contents(l.Value).Select(e => e.Item).ToList()));
        var holding = contents.Where(l => l.Value.Entries.Any(e => items.Find(e) is not null)).Select(l => l.Key).ToHashSet();
        return
        [
            .. contents.Where(l => l.Value.Entries.Any(holding.Contains))
                .Select(l => new LootList(l.Key, l.Value.EditorID, l.Value.Entries.Select(e => e.ModKey).Where(m => m != l.Key.ModKey).Distinct().Count()))
                .OrderByDescending(l => l.Mods).ThenBy(l => l.EditorId, StringComparer.OrdinalIgnoreCase),
        ];
    }
}
