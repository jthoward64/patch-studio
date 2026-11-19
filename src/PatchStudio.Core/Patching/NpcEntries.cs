// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Patching;

/// <summary>What an NPC holds: its factions, perks, spells and inventory.</summary>
public enum NpcEntryKind
{
    Faction,
    Perk,

    /// <summary>A spell, leveled spell or shout.</summary>
    Spell,

    /// <summary>An inventory entry.</summary>
    Item,
}

/// <summary>One thing an NPC holds, or held until an Edit took it out.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Form">The faction, perk, spell or item.</param>
/// <param name="Amount">A faction's rank or an item's count; null for perks and spells.</param>
/// <param name="By">What put it there; null for the record's own plugin.</param>
/// <param name="RemovedBy">What took it out; null while the NPC holds it.</param>
public sealed record NpcEntry(NpcEntryKind Kind, FormKey Form, int? Amount, EditOrigin? By, EditOrigin? RemovedBy = null)
{
    public bool Held => RemovedBy is null;
}

/// <param name="Link">The default or sleep outfit.</param>
/// <param name="Form">The outfit; null for none.</param>
/// <param name="By">What set it; null for the record's own plugin.</param>
public sealed record NpcOutfit(RecordLink Link, FormKey? Form, EditOrigin? By);

/// <summary>An NPC's entries and outfits as Edits leave them, each with what put it there.</summary>
/// <param name="Entries">Its plugin's entries in the plugin's order, then those Edits add in their order; an entry an Edit took out stays, marked.</param>
/// <param name="Outfits">The outfit links the NPC has.</param>
public sealed record NpcEntries(IReadOnlyList<NpcEntry> Entries, IReadOnlyList<NpcOutfit> Outfits)
{
    private static readonly NpcEntryKind[] Listed = [NpcEntryKind.Faction, NpcEntryKind.Perk, NpcEntryKind.Spell];

    private static readonly RecordLink[] OutfitLinks = [RecordLink.DefaultOutfit, RecordLink.SleepOutfit];

    /// <summary>Whether the record is an NPC.</summary>
    public static bool Applies(IRecordContext record) => record.Entries(RecordList.Factions) is not null;

    /// <summary>The list a kind of entry is held in; null for inventory.</summary>
    public static RecordList? ListOf(NpcEntryKind kind) => kind switch
    {
        NpcEntryKind.Faction => RecordList.Factions,
        NpcEntryKind.Perk => RecordList.Perks,
        NpcEntryKind.Spell => RecordList.Spells,
        _ => null,
    };

    /// <summary>Whether the NPC holds the item, as the game counts it: the counts of its entries summed in 32 bits.</summary>
    public bool Holds(FormKey item) => Entries.Where(e => e is { Kind: NpcEntryKind.Item, Held: true } && e.Form == item).Aggregate(0, (sum, e) => unchecked(sum + e.Amount!.Value)) != 0;

    /// <summary>The NPC once the Edits that target it apply, in order.</summary>
    /// <param name="record">The NPC as the load order leaves it.</param>
    /// <param name="edits">Edits with their origins; those targeting other records are skipped.</param>
    /// <returns>Null for a record that is not an NPC.</returns>
    public static NpcEntries? Of(IRecordContext record, IEnumerable<AppliedEdit> edits)
    {
        if (!Applies(record))
        {
            return null;
        }
        var reader = RecordReaders.Of(record.Record);
        var ranks = reader.FactionRanks(record.Record);
        List<NpcEntry> entries =
        [
            .. Listed.SelectMany(kind => (record.Entries(ListOf(kind)!.Value) ?? new HashSet<FormKey>()).Select(form =>
                new NpcEntry(kind, form, kind == NpcEntryKind.Faction ? ranks?.GetValueOrDefault(form) : null, null))),
            .. reader.Contents(record.Record).Select(c => new NpcEntry(NpcEntryKind.Item, c.Item, c.Count, null)),
        ];
        var outfits = OutfitLinks.Where(l => reader.HasLink(record.Record, l)).ToDictionary(l => l, l => new NpcOutfit(l, record.Link(l), null));
        foreach (var applied in edits.Where(e => e.Edit.Target == record.FormKey))
        {
            Apply(entries, outfits, applied.Edit.Change, applied.Origin);
        }
        return new NpcEntries(entries, [.. OutfitLinks.Where(outfits.ContainsKey).Select(l => outfits[l])]);
    }

    private static void Apply(List<NpcEntry> entries, Dictionary<RecordLink, NpcOutfit> outfits, Change change, EditOrigin origin)
    {
        switch (change)
        {
            case AddEntry add when KindOf(add.List) is { } kind && !entries.Any(e => e.Held && e.Kind == kind && e.Form == add.Form):
                entries.RemoveAll(e => e.Kind == kind && e.Form == add.Form);
                entries.Add(new NpcEntry(kind, add.Form, kind == NpcEntryKind.Faction ? add.Rank : null, origin));
                break;
            case RemoveEntry remove when KindOf(remove.List) is { } kind:
                Take(entries, e => e.Kind == kind && e.Form == remove.Form, origin, first: false);
                break;
            case DistributeItem item when !(item.Once && new NpcEntries(entries, []).Holds(item.Item)):
                entries.Add(new NpcEntry(NpcEntryKind.Item, item.Item, item.Count, origin));
                break;
            case RemoveItem remove:
                Take(entries, e => e.Kind == NpcEntryKind.Item && remove.Takes(e.Form, null, e.Amount), origin, remove.First);
                break;
            case ClearItems:
                Take(entries, e => e.Kind == NpcEntryKind.Item, origin, first: false);
                break;
            case SetLink set when outfits.ContainsKey(set.Link):
                outfits[set.Link] = new NpcOutfit(set.Link, set.Value, origin);
                break;
            default:
                break;
        }
    }

    // marks the held entries passing as taken out by the origin
    private static void Take(List<NpcEntry> entries, Func<NpcEntry, bool> takes, EditOrigin origin, bool first)
    {
        for (var i = 0; i < entries.Count; i++)
        {
            if (entries[i].Held && takes(entries[i]))
            {
                entries[i] = entries[i] with { RemovedBy = origin };
                if (first)
                {
                    return;
                }
            }
        }
    }

    private static NpcEntryKind? KindOf(RecordList list) => list switch
    {
        RecordList.Factions => NpcEntryKind.Faction,
        RecordList.Perks => NpcEntryKind.Perk,
        RecordList.Spells => NpcEntryKind.Spell,
        _ => null,
    };
}
