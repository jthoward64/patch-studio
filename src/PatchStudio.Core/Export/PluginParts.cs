// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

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
internal sealed record PartsLaid(IReadOnlyList<Part> Parts, IReadOnlyDictionary<FormKey, FormKey> Moved);

/// <summary>Lays a built plugin's records out over plugins.</summary>
internal static class PluginParts
{
    /// <param name="records">Every record of the built plugin, created ones keyed to <paramref name="keyOf"/> 0.</param>
    /// <param name="keyOf">The key of each plugin by index.</param>
    /// <param name="light">The IDs a light plugin may create records with; null when the game has none.</param>
    /// <param name="layout">The choices.</param>
    /// <param name="loadIndex">Where a plugin sits in the load order, so the plugins they patch follow it.</param>
    public static PartsLaid Lay(IReadOnlyList<PartRecord> records, Func<int, ModKey> keyOf, (uint Low, uint High)? light, PluginLayout layout, Func<ModKey, int> loadIndex)
    {
        var capacity = light is { } range ? (int)(range.High - range.Low + 1) : 0;
        var created = records.Where(r => r.Created).ToList();
        var chunks = layout.Light && layout.SpreadNew && light is not null && created.Count > capacity ? Chunks(created, capacity) : [created];
        var parts = new List<Filling>();
        var partOf = new Dictionary<FormKey, int>();
        foreach (var chunk in chunks)
        {
            var part = new Filling(parts.Count);
            parts.Add(part);
            chunk.ForEach(r => partOf[r.Key] = part.Index);
            part.Add(chunk, Needs(chunk, partOf, keyOf, part.Index));
        }
        var start = chunks.Count > 1 ? chunks.Count : 0;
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
        var laid = new List<Part>();
        foreach (var part in parts)
        {
            var own = part.Records.Where(r => r.Created).Select(r => r.Key.ID).ToList();
            var isLight = layout.Light && light is not null && own.Count <= capacity;
            var ids = isLight ? Compact(own, light!.Value) : own.ToDictionary(id => id);
            foreach (var record in part.Records.Where(r => r.Created))
            {
                var key = new FormKey(keyOf(part.Index), ids[record.Key.ID]);
                if (key != record.Key)
                {
                    moved[record.Key] = key;
                }
            }
            laid.Add(new Part([.. part.Records.Select(r => r.Key)], isLight));
        }
        return new PartsLaid(laid, moved);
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

    // created records in plugins of at most capacity each, a record no later than any it links to
    private static List<List<PartRecord>> Chunks(List<PartRecord> created, int capacity)
    {
        List<List<PartRecord>> chunks = [[]];
        foreach (var cluster in Clusters(created))
        {
            if (chunks[^1].Count > 0 && chunks[^1].Count + cluster.Count > capacity)
            {
                chunks.Add([]);
            }
            chunks[^1].AddRange(cluster);
        }
        return chunks;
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

    // IDs in range keep their place; the rest take the free ones from the top, the highest first, so earlier IDs keep theirs as more are made
    private static Dictionary<uint, uint> Compact(List<uint> ids, (uint Low, uint High) range)
    {
        var map = ids.Where(id => id >= range.Low && id <= range.High).ToDictionary(id => id);
        var free = new Stack<uint>();
        for (var id = range.Low; id <= range.High; id++)
        {
            if (!map.ContainsKey(id))
            {
                free.Push(id);
            }
        }
        foreach (var id in ids.Where(id => !map.ContainsKey(id)).OrderDescending())
        {
            map[id] = free.Count > 0 ? free.Pop() : id;
        }
        return map;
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
