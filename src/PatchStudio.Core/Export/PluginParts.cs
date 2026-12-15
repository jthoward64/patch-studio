// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>A record of a built plugin, as a split weighs it.</summary>
/// <param name="Key">The record.</param>
/// <param name="Created">The plugin creates it rather than overriding it.</param>
/// <param name="Masters">Plugins of the load order it needs as masters, its parents' included.</param>
/// <param name="Links">The created records it links to, other than itself.</param>
internal sealed record PartRecord(FormKey Key, bool Created, IReadOnlySet<ModKey> Masters, IReadOnlySet<FormKey> Links);

/// <param name="Records">Its records, in the order the built plugin holds them.</param>
/// <param name="Light">Flagged light.</param>
internal sealed record Part(IReadOnlyList<FormKey> Records, bool Light);

/// <param name="Parts">The plugins, the first under the export's own name.</param>
/// <param name="Moved">The key each created record takes where it differs from the built one.</param>
/// <param name="Places">Where each created record stands.</param>
internal sealed record PartsLaid(IReadOnlyList<Part> Parts, IReadOnlyDictionary<FormKey, FormKey> Moved, IReadOnlyDictionary<FormKey, PartId> Places);

internal static class PluginParts
{
    // the highest ID a plugin may hold
    private const uint MaxId = 0xFFFFFF;

    /// <param name="records">Every record of the built plugin, created ones keyed to <paramref name="keyOf"/> 0.</param>
    /// <param name="keyOf">The key of each plugin by index.</param>
    /// <param name="low">The lowest ID a created record may take.</param>
    /// <param name="light">The highest ID a light plugin may hold; null when the game has none.</param>
    /// <param name="layout">The choices.</param>
    /// <param name="loadIndex">Where a plugin sits in the load order, so the plugins they patch follow it.</param>
    /// <param name="placed">Where created records already stand, by their key in the built plugin; they keep it.</param>
    /// <param name="taken">Every place taken, those of forms no longer created included; no new record takes one.</param>
    public static PartsLaid Lay(
        IReadOnlyList<PartRecord> records, Func<int, ModKey> keyOf, uint low, uint? light, PluginLayout layout, Func<ModKey, int> loadIndex,
        IReadOnlyDictionary<FormKey, PartId> placed, IReadOnlySet<PartId> taken)
    {
        var created = records.Where(r => r.Created).ToList();
        var places = Place(created, low, layout.Light ? light : null, layout.Light && layout.SpreadNew, placed, taken);
        var parts = new List<Filling>();
        var partOf = places.ToDictionary(p => p.Key, p => p.Value.Part);
        foreach (var group in created.GroupBy(r => places[r.Key].Part).OrderBy(g => g.Key))
        {
            var part = Into(parts, group.Key);
            List<PartRecord> all = [.. group];
            part.Add(all, Needs(all, partOf, keyOf, part.Index));
        }
        var start = parts.Count > 1 ? parts.Count : 0;
        var units = records.Where(r => !r.Created)
            .GroupBy(r => r.Key.ModKey)
            .OrderBy(g => loadIndex(g.Key))
            .ThenBy(g => g.Key.FileName.String, StringComparer.OrdinalIgnoreCase);
        foreach (var unit in units)
        {
            List<PartRecord> all = [.. unit];
            if (!layout.Split)
            {
                Into(parts, start).Add(all, Needs(all, partOf, keyOf, start));
            }
            else if (!Place(parts, start, all, partOf, keyOf))
            {
                // a mod's records needing more masters than one plugin holds go their own ways; one that alone needs more is left to fail the write
                foreach (var record in all)
                {
                    if (!Place(parts, start, [record], partOf, keyOf))
                    {
                        var alone = parts.Skip(start).First(p => p.Records.Count == 0);
                        alone.Add([record], Needs([record], partOf, keyOf, alone.Index));
                    }
                }
            }
        }
        if (parts.Count == 0)
        {
            parts.Add(new Filling(0));
        }
        var moved = new Dictionary<FormKey, FormKey>();
        foreach (var record in created)
        {
            var key = new FormKey(keyOf(places[record.Key].Part), places[record.Key].Id);
            if (key != record.Key)
            {
                moved[record.Key] = key;
            }
        }
        List<Part> laid =
        [
            .. parts.Select(part => new Part(
                [.. part.Records.Select(r => r.Key)],
                layout.Light && light is { } high && part.Records.Where(r => r.Created).All(r => places[r.Key].Id <= high))),
        ];
        return new PartsLaid(laid, moved, places);
    }

    // the created records not placed take the lowest free IDs, a cluster at a time in the order they link, in the first plugin from the last one
    // a cluster links to with room; a plugin has room up to the light limit when new records spread over light plugins, else up to the top
    private static Dictionary<FormKey, PartId> Place(
        List<PartRecord> created, uint low, uint? light, bool spread, IReadOnlyDictionary<FormKey, PartId> placed, IReadOnlySet<PartId> taken)
    {
        var places = created.Where(r => placed.ContainsKey(r.Key)).ToDictionary(r => r.Key, r => placed[r.Key]);
        var used = taken.Concat(places.Values).GroupBy(p => p.Part).ToDictionary(g => g.Key, g => g.Select(p => p.Id).ToHashSet());
        foreach (var cluster in Clusters([.. created.Where(r => !places.ContainsKey(r.Key))]))
        {
            var part = cluster.SelectMany(r => r.Links).Where(places.ContainsKey).Select(l => places[l].Part).DefaultIfEmpty().Max();
            while (true)
            {
                var ids = Free(used.GetValueOrDefault(part) ?? [], low, spread && light is { } high ? high : MaxId, cluster.Count);
                if (ids is null && spread)
                {
                    part++;
                    continue;
                }
                ids ??= Free(used.GetValueOrDefault(part) ?? [], low, MaxId, cluster.Count) ?? throw new InvalidOperationException("No free IDs left in a plugin");
                if (!used.TryGetValue(part, out var inPart))
                {
                    used[part] = inPart = [];
                }
                foreach (var (record, id) in cluster.Zip(ids))
                {
                    places[record.Key] = new PartId(part, id);
                    inPart.Add(id);
                }
                break;
            }
        }
        return places;
    }

    // the lowest count IDs from low to high not used; null when there are fewer
    private static List<uint>? Free(HashSet<uint> used, uint low, uint high, int count)
    {
        var free = new List<uint>(count);
        for (var id = low; id <= high && free.Count < count; id++)
        {
            if (!used.Contains(id))
            {
                free.Add(id);
            }
        }
        return free.Count == count ? free : null;
    }

    private static Filling Into(List<Filling> parts, int index)
    {
        while (parts.Count <= index)
        {
            parts.Add(new Filling(parts.Count));
        }
        return parts[index];
    }

    // the first plugin from start that holds the records within the master limit, else a new one
    private static bool Place(List<Filling> parts, int start, List<PartRecord> records, Dictionary<FormKey, int> partOf, Func<int, ModKey> keyOf)
    {
        for (var i = start; ; i++)
        {
            var part = Into(parts, i);
            var needs = Needs(records, partOf, keyOf, i);
            if (part.Masters.Count + needs.Count(m => !part.Masters.Contains(m)) <= PluginLayout.MasterLimit)
            {
                part.Add(records, needs);
                return true;
            }
            if (part.Records.Count == 0)
            {
                return false;
            }
        }
    }

    private static HashSet<ModKey> Needs(IEnumerable<PartRecord> records, Dictionary<FormKey, int> partOf, Func<int, ModKey> keyOf, int index)
    {
        HashSet<ModKey> needs = [];
        foreach (var record in records)
        {
            needs.UnionWith(record.Masters);
            needs.UnionWith(record.Links.Select(l => keyOf(partOf.GetValueOrDefault(l))));
        }
        needs.Remove(keyOf(index));
        return needs;
    }

    // records linking to each other in a ring, each cluster after every cluster it links to
    private static List<List<PartRecord>> Clusters(List<PartRecord> created)
    {
        var byKey = created.ToDictionary(r => r.Key);
        var order = new Dictionary<FormKey, int>();
        var low = new Dictionary<FormKey, int>();
        var stack = new Stack<PartRecord>();
        var onStack = new HashSet<FormKey>();
        var clusters = new List<List<PartRecord>>();
        void Visit(PartRecord record)
        {
            order[record.Key] = low[record.Key] = order.Count;
            stack.Push(record);
            onStack.Add(record.Key);
            foreach (var link in record.Links.Where(byKey.ContainsKey).Order())
            {
                if (!order.TryGetValue(link, out var seen))
                {
                    Visit(byKey[link]);
                    low[record.Key] = Math.Min(low[record.Key], low[link]);
                }
                else if (onStack.Contains(link))
                {
                    low[record.Key] = Math.Min(low[record.Key], seen);
                }
            }
            if (low[record.Key] == order[record.Key])
            {
                var cluster = new List<PartRecord>();
                PartRecord popped;
                do
                {
                    popped = stack.Pop();
                    onStack.Remove(popped.Key);
                    cluster.Add(popped);
                }
                while (popped.Key != record.Key);
                clusters.Add([.. cluster.OrderBy(r => r.Key.ID)]);
            }
        }
        foreach (var record in created.OrderBy(r => r.Key.ID).Where(r => !order.ContainsKey(r.Key)))
        {
            Visit(record);
        }
        return clusters;
    }

    private sealed class Filling(int index)
    {
        public int Index { get; } = index;

        public List<PartRecord> Records { get; } = [];

        public HashSet<ModKey> Masters { get; } = [];

        public void Add(IEnumerable<PartRecord> records, IEnumerable<ModKey> masters)
        {
            Records.AddRange(records);
            Masters.UnionWith(masters);
        }
    }
}
