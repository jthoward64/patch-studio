// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits.Entries;

/// <summary>The rows of one kind of entry across the selected NPCs.</summary>
internal static class EntryRows
{
    /// <returns>A row for each form any NPC holds or had taken out, in the order they first come.</returns>
    public static IReadOnlyList<EntryRow> Of(NpcEntryKind kind, EntriesSelection selection) =>
    [
        .. selection.Npcs.SelectMany(n => n.Entries.Entries).Where(e => e.Kind == kind).Select(e => e.Form).Distinct()
            .Select(form => Row(kind, form, selection)),
    ];

    private static EntryRow Row(NpcEntryKind kind, FormKey form, EntriesSelection selection)
    {
        var npcs = selection.Npcs
            .Select(n => (n.Record, Entries: n.Entries.Entries.Where(e => e.Kind == kind && e.Form == form).ToList()))
            .Where(n => n.Entries.Count > 0)
            .ToList();
        var holding = npcs.Select(n => (n.Record, Held: n.Entries.Where(e => e.Held).ToList())).Where(n => n.Held.Count > 0).ToList();
        var label = selection.FormName(form);
        var amounts = (holding.Count > 0 ? holding.Select(n => Amount(kind, n.Held)) : npcs.Select(n => Amount(kind, n.Entries))).Distinct().ToList();
        var count = (short)Math.Clamp(amounts.FirstOrDefault() ?? 1, 1, short.MaxValue);
        var (source, tip) = holding.Count > 0
            ? EntrySources.Of(holding.SelectMany(n => n.Held.Select(e => (n.Record, e.By))), selection.TraitName)
            : EntrySources.Of(npcs.SelectMany(n => n.Entries.Select(e => (n.Record, e.RemovedBy))), selection.TraitName);
        return new EntryRow(
            label,
            holding.Count > 0 && amounts is [{ } one] ? Detail(kind, one) : null,
            holding.Count > 0 ? source : Formats.Format(Formats.EntryRemovedBy, source),
            tip,
            holding.Count > 0 && holding.Count < selection.Npcs.Count,
            holding.Count == 0,
            holding.Any(n => n.Held.Any(e => e.By?.Own() is not null)),
            Formats.Format(Formats.EntryRemoveNamed, label),
            Formats.Format(Formats.EntryGiveNamed, label),
            new EntryChange(kind, form, false, count),
            new EntryChange(kind, form, true, count));
    }

    // an item's count as the game sums it; a faction's rank
    private static int? Amount(NpcEntryKind kind, List<NpcEntry> entries) => kind switch
    {
        NpcEntryKind.Item => entries.Aggregate(0, (sum, e) => unchecked(sum + (e.Amount ?? 0))),
        NpcEntryKind.Faction => entries[0].Amount,
        _ => null,
    };

    private static string Detail(NpcEntryKind kind, int amount) =>
        Formats.Format(kind == NpcEntryKind.Faction ? Formats.EntryRank : Formats.EntryCount, amount.ToString(CultureInfo.CurrentCulture));
}
