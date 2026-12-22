// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Records.Placement;

/// <param name="Holder">The leveled list or container.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Level">The level like items sit at in it; 1 in a container.</param>
/// <param name="Like">The like items it holds, most alike first.</param>
public sealed record SuggestedPlace(FormKey Holder, PlaceKind Kind, short Level, IReadOnlyList<FormKey> Like);

/// <summary>Where to hand out items: the lists, vendors and containers that hold the items most like each, read once of the records given.</summary>
/// <param name="records">The modlist's records.</param>
public sealed class ItemPlaces(RecordResolver records)
{
    private const int Neighbours = 10;
    // the places best suggested an item no list holds, whose levels give its own
    private const int Suggested = 3;
    private readonly Lazy<Dictionary<FormKey, FormKey>> _copies = new(() => Copies(records));
    private readonly ConcurrentDictionary<string, Lazy<(LikeItems Like, IReadOnlyDictionary<FormKey, int> Index)>> _kinds = new(StringComparer.Ordinal);
    private PlaceHolders? _holders;

    /// <param name="kind">The items' type.</param>
    /// <param name="items">The items.</param>
    /// <param name="count">How many places for each.</param>
    /// <returns>Each item's places, best first; none of those already holding it.</returns>
    public IReadOnlyDictionary<FormKey, IReadOnlyList<SuggestedPlace>> Of(RecordKind kind, IReadOnlyList<RecordSummary> items, int count = 10)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(items);
        var copies = _copies.Value;
        var holders = Holders();
        var (like, index) = _kinds.GetOrAdd(kind.Name, _ => new(() => Items(kind))).Value;
        return items.DistinctBy(i => i.FormKey).ToDictionary(i => i.FormKey, i =>
        {
            var own = copies.GetValueOrDefault(i.FormKey, i.FormKey);
            return index.TryGetValue(own, out var at) ? Places(like.Nearest(at, Neighbours), holders, holders.Held.GetValueOrDefault(own), count) : [];
        });
    }

    /// <summary>The level items are handed out from: the middle of the levels lists hold them at, or for those no list holds, of the lists best suggested for them; 1 with neither.</summary>
    /// <param name="kind">The items' type.</param>
    /// <param name="items">The items.</param>
    public short Level(RecordKind kind, IReadOnlyList<RecordSummary> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var copies = _copies.Value;
        var holders = Holders();
        List<short> levels =
        [
            .. items.SelectMany(i =>
            {
                var listed = (holders.Held.GetValueOrDefault(copies.GetValueOrDefault(i.FormKey, i.FormKey)) ?? new Dictionary<FormKey, IReadOnlyList<short>>())
                    .Where(h => holders.Kinds[h.Key] != PlaceKind.Container).SelectMany(h => h.Value).ToList();
                return listed.Count > 0 ? listed : Of(kind, [i], Suggested)[i.FormKey].Where(p => p.Kind != PlaceKind.Container).Select(p => p.Level);
            }),
        ];
        return Median(levels);
    }

    /// <summary>The items of the type most like one, most alike first, each with how alike from 0 to 1; those of its name left out.</summary>
    /// <param name="kind">The item's type.</param>
    /// <param name="item">The item.</param>
    /// <param name="count">How many.</param>
    public IReadOnlyList<(FormKey Item, double Alike)> Nearest(RecordKind kind, FormKey item, int count)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var (like, index) = _kinds.GetOrAdd(kind.Name, _ => new(() => Items(kind))).Value;
        return index.TryGetValue(_copies.Value.GetValueOrDefault(item, item), out var at) ? like.Nearest(at, count) : [];
    }

    /// <summary>The places suggested for several items together: those suggested for more of them first, then those ranked higher; each at the middle of its levels.</summary>
    /// <param name="each">Each item's places, best first.</param>
    /// <param name="count">How many.</param>
    public static IReadOnlyList<SuggestedPlace> Shared(IEnumerable<IReadOnlyList<SuggestedPlace>> each, int count)
    {
        ArgumentNullException.ThrowIfNull(each);
        return
        [
            .. each.SelectMany(places => places.Select((place, rank) => (place, rank)))
                .GroupBy(p => p.place.Holder)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Min(p => p.rank)).ThenBy(g => g.Key.ToString(), StringComparer.Ordinal)
                .Take(count)
                .Select(g => new SuggestedPlace(g.Key, g.First().place.Kind, Median([.. g.Select(p => p.place.Level)]), [.. g.SelectMany(p => p.place.Like).Distinct()])),
        ];
    }

    private PlaceHolders Holders()
    {
        var copies = _copies.Value;
        return LazyInitializer.EnsureInitialized(ref _holders, () => PlaceHolders.Of(records, k => copies.TryGetValue(k, out var t) ? t : null));
    }

    private (LikeItems, IReadOnlyDictionary<FormKey, int>) Items(RecordKind kind)
    {
        var keywords = records.FindKind("Keyword") is { } keyword ? records.Catalog(keyword) : null;
        var copies = _copies.Value;
        List<(FormKey Item, string Name, IReadOnlyList<string> Tokens)> named =
        [
            .. records.Records(kind, records.Catalog(kind).Records).Where(r => !copies.ContainsKey(r.Key)).Select(r => (r.Key, Reader: RecordReaders.Of(r.Value), Record: r.Value))
                .Select(r => (r.Key, Name: r.Reader.Name(r.Record)?.Trim() ?? "", r.Record, r.Reader))
                .Where(r => r.Name.Length > 0)
                .OrderBy(r => r.Key.ToString(), StringComparer.Ordinal)
                .Select(r => (r.Key, r.Name, ItemTokens.Of(r.Record, r.Reader, k => keywords?.Find(k)?.EditorId))),
        ];
        return (new LikeItems(named), named.Select((n, i) => (n.Item, i)).ToDictionary(n => n.Item, n => n.i));
    }

    // armors that copy another, such as enchanted ones, stand for the armor they copy
    private static Dictionary<FormKey, FormKey> Copies(RecordResolver records)
    {
        if (records.FindKind("Armor") is not { } armor)
        {
            return [];
        }
        var read = records.Records(armor, records.Catalog(armor).Records);
        return read.Select(r => (r.Key, Template: RecordReaders.Of(r.Value).Template(r.Value))).Where(c => c.Template is { } t && read.ContainsKey(t))
            .ToDictionary(c => c.Key, c => c.Template!.Value);
    }

    private static IReadOnlyList<SuggestedPlace> Places(
        IReadOnlyList<(FormKey Item, double Alike)> nearest, PlaceHolders holders, IReadOnlyDictionary<FormKey, IReadOnlyList<short>>? already, int count)
    {
        Dictionary<FormKey, (double Votes, List<short> Levels, List<FormKey> Like)> votes = [];
        foreach (var (item, alike) in nearest)
        {
            foreach (var (holder, levels) in holders.Held.GetValueOrDefault(item) ?? new Dictionary<FormKey, IReadOnlyList<short>>())
            {
                if (already?.ContainsKey(holder) == true)
                {
                    continue;
                }
                var vote = votes.TryGetValue(holder, out var v) ? v : (0, [], []);
                vote.Levels.AddRange(levels);
                vote.Like.Add(item);
                votes[holder] = (vote.Votes + alike, vote.Levels, vote.Like);
            }
        }
        return
        [
            .. votes.OrderByDescending(v => v.Value.Votes).ThenBy(v => v.Key.ToString(), StringComparer.Ordinal).Take(count)
                .Select(v => new SuggestedPlace(v.Key, holders.Kinds[v.Key], Median(v.Value.Levels), v.Value.Like)),
        ];
    }

    private static short Median(List<short> levels)
    {
        var sorted = levels.Order().ToList();
        return sorted.Count == 0 ? (short)1 : sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (short)Math.Round((sorted[(sorted.Count / 2) - 1] + sorted[sorted.Count / 2]) / 2.0);
    }
}
