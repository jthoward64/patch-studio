// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Import;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Records.Placement;

/// <param name="Group">A faction or class enough of whose members wear like outfits.</param>
/// <param name="Levels">The levels of those members.</param>
/// <param name="Like">The like outfits they wear, most alike first.</param>
public sealed record SuggestedWearers(NpcGroup Group, LevelRange? Levels, IReadOnlyList<FormKey> Like);

/// <param name="Outfit">An outfit NPCs wear by default.</param>
/// <param name="Wearers">How many NPCs wear it.</param>
public sealed record LikeOutfit(FormKey Outfit, int Wearers);

/// <param name="Groups">The groups to give it, the most alike first.</param>
/// <param name="Outfits">The worn outfits it could join as an alternative, the most alike first.</param>
public sealed record OutfitSuggestions(IReadOnlyList<SuggestedWearers> Groups, IReadOnlyList<LikeOutfit> Outfits)
{
    public static readonly OutfitSuggestions None = new([], []);
}

/// <summary>Who to give an outfit: the NPCs wearing outfits whose armors are most like its own.</summary>
public static class OutfitWearers
{
    private const int Neighbours = 20;
    private const int LikeOutfits = 10;
    // a faction or class is suggested only with this many members wearing like outfits
    private const int Members = 2;
    // leveled lists inside leveled lists an outfit's armors are found through
    private const int Depth = 4;

    /// <param name="records">The modlist's records, the project's own included.</param>
    /// <param name="places">Where items are handed out, whose likeness of armors it goes by.</param>
    /// <param name="outfits">The outfits to give, as one.</param>
    /// <param name="live">What an outfit or leveled list holds as the project leaves it; null to read the modlist's record.</param>
    /// <param name="count">How many.</param>
    /// <returns>None for outfits holding no armor.</returns>
    public static OutfitSuggestions Of(
        RecordResolver records, ItemPlaces places, IReadOnlyList<FormKey> outfits, Func<FormKey, IEnumerable<FormKey>?> live, int count = 6)
    {
        ArgumentNullException.ThrowIfNull(live);
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(places);
        if (records.FindKind("Armor") is not { } armorKind || records.FindKind("Outfit") is not { } outfitKind || records.FindKind("Npc") is not { } npcKind)
        {
            return OutfitSuggestions.None;
        }
        var armors = records.Catalog(armorKind);
        var lists = records.FindKind("LeveledItem") is { } listKind ? records.Records(listKind, records.Catalog(listKind).Records) : new Dictionary<FormKey, IMajorRecordGetter>();
        bool Armor(FormKey f) => armors.Find(f) is not null;
        IEnumerable<FormKey>? Listed(FormKey f) => lists.TryGetValue(f, out var list) ? Contents(list) : null;
        var worn = records.Records(outfitKind, records.Catalog(outfitKind).Records).ToDictionary(o => o.Key, o => Armors(Contents(o.Value), Listed, Armor, Depth));
        HashSet<FormKey> own = [.. outfits.SelectMany(o => Armors(live(o) ?? Listed(o) ?? worn.GetValueOrDefault(o) ?? [], f => live(f) ?? Listed(f), Armor, Depth))];
        if (own.Count == 0)
        {
            return OutfitSuggestions.None;
        }
        // for each of its armors, how alike every other armor is
        var alike = own.ToDictionary(p => p, p => places.Nearest(armorKind, p, Neighbours).Append((p, 1.0)).GroupBy(n => n.Item1).ToDictionary(g => g.Key, g => g.Max(n => n.Item2)));
        var scores = worn.Where(o => !outfits.Contains(o.Key) && o.Value.Count > 0)
            .ToDictionary(o => o.Key, o => alike.Values.Average(a => o.Value.Max(q => a.GetValueOrDefault(q))));
        List<(FormKey Outfit, double Score)> ranked = [.. scores.Where(s => s.Value > 0).OrderByDescending(s => s.Value).ThenBy(s => s.Key.ToString(), StringComparer.Ordinal)
            .Take(LikeOutfits).Select(s => (s.Key, s.Value))];
        var like = ranked.ToDictionary(r => r.Outfit, r => r.Score);
        var npcs = records.Records(npcKind, records.Catalog(npcKind).Records)
            .Select(n => (n.Key, Reader: RecordReaders.Of(n.Value), Record: n.Value))
            .Select(n => (n.Key, Outfit: n.Reader.Link(n.Record, RecordLink.DefaultOutfit), n.Reader, n.Record))
            .Where(n => n.Outfit is not null)
            .ToList();
        var wearers = npcs.CountBy(n => n.Outfit!.Value).ToDictionary();
        List<(SuggestedWearers Wearers, double Score)> found = [];
        foreach (var members in npcs.SelectMany(n => Groups(n.Reader, n.Record).Select(g => (Group: g, Npc: n))).GroupBy(m => m.Group))
        {
            var liking = members.Where(m => like.ContainsKey(m.Npc.Outfit!.Value)).ToList();
            if (liking.Count < Members)
            {
                continue;
            }
            var levels = liking.Select(m => Level(m.Npc.Reader, m.Npc.Record)).OfType<short>().ToList();
            found.Add((new SuggestedWearers(members.Key, levels.Count > 0 ? new LevelRange(levels.Min(), levels.Max()) : null,
                [.. liking.Select(m => m.Npc.Outfit!.Value).Distinct().OrderByDescending(o => like[o])]), members.Average(m => like.GetValueOrDefault(m.Npc.Outfit!.Value))));
        }
        return new(
            [.. found.OrderByDescending(f => f.Score).ThenBy(f => f.Wearers.Group.Form.ToString(), StringComparer.Ordinal).Take(count).Select(f => f.Wearers)],
            [.. ranked.Select(r => r.Outfit).Where(wearers.ContainsKey).Take(count).Select(o => new LikeOutfit(o, wearers[o]))]);
    }

    private static IEnumerable<FormKey> Contents(IMajorRecordGetter record) => RecordReaders.Of(record).Contents(record).Select(c => c.Item);

    private static HashSet<FormKey> Armors(IEnumerable<FormKey> items, Func<FormKey, IEnumerable<FormKey>?> listed, Func<FormKey, bool> armor, int depth)
    {
        HashSet<FormKey> found = [];
        foreach (var item in items)
        {
            if (armor(item))
            {
                found.Add(item);
            }
            else if (depth > 0 && listed(item) is { } inside)
            {
                found.UnionWith(Armors(inside, listed, armor, depth - 1));
            }
        }
        return found;
    }

    private static IEnumerable<NpcGroup> Groups(IRecordReader reader, IMajorRecordGetter npc) =>
    [
        .. (reader.Entries(npc, RecordList.Factions) ?? new HashSet<FormKey>()).Select(f => new NpcGroup(NpcGroupKind.Faction, f)),
        .. reader.Link(npc, RecordLink.Class) is { } npcClass ? [new NpcGroup(NpcGroupKind.Class, npcClass)] : Array.Empty<NpcGroup>(),
    ];

    // a level that follows the player's goes by its lowest
    private static short? Level(IRecordReader reader, IMajorRecordGetter npc) =>
        (reader.Get(npc, RecordField.Level) ?? reader.Get(npc, RecordField.CalcLevelMin)) is { } level and > 0 ? (short)level : null;
}
