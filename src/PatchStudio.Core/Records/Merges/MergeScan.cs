// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Bash;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records.Merges;

/// <summary>The leveled lists, containers and NPC inventories of a modlist that two or more plugins override, merged over their chains.</summary>
internal static class MergeScan
{
    private sealed record Read(int Order, ModKey Plugin, IReadOnlySet<ModKey> Masters, IReadOnlySet<string> Tags, IReadOnlyList<(MergeKind Kind, FormKey Record, IReadOnlyList<object> Entries, ListFields? Fields)> Records);

    /// <summary>Those whose merge differs from the winner's version, by type and then record; a plugin that cannot be read is left out.</summary>
    /// <param name="data">The modlist's data.</param>
    public static IReadOnlyList<MergedRecord> Of(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var kinds = MergeKind.For(data.Source.Release);
        if (kinds.Count == 0)
        {
            return [];
        }
        var reader = new PluginReader(data);
        var active = data.LoadOrder.Active.ToList();
        var counts = active.AsParallel()
            .SelectMany(p => Untrusted.Run(() => Keys(reader, p, kinds)).TryGet(out var keys, out _) ? keys : [])
            .GroupBy(k => k).Where(g => g.Count() >= 3).Select(g => g.Key).ToHashSet();
        if (counts.Count == 0)
        {
            return [];
        }
        var tags = BashTags.Of(data);
        var reads = active.Select((p, i) => (p, i)).AsParallel()
            .Select(x => Untrusted.Run(() => Versions(reader, x.p, x.i, kinds, counts, tags)).TryGet(out var read, out _) ? read : null)
            .OfType<Read>().OrderBy(r => r.Order).ToList();
        var chains = reads
            .SelectMany(r => r.Records.Select(v => (v.Kind, v.Record, Version: new MergeVersion<object>(r.Plugin, r.Masters, r.Tags, v.Entries), v.Fields)))
            .GroupBy(v => (v.Kind, v.Record));
        List<MergedRecord> merged = [];
        foreach (var chain in chains.Where(c => c.Count() >= 3))
        {
            if (Merge(chain.Key.Kind, chain.Key.Record, [.. chain.Select(c => c.Version)], chain.ToDictionary(c => c.Version, c => c.Fields)) is { } record)
            {
                merged.Add(record);
            }
        }
        return [.. merged.OrderBy(m => kinds.ToList().IndexOf(m.Kind)).ThenBy(m => m.Record.ToString(), StringComparer.Ordinal)];
    }

    private static MergedRecord? Merge(MergeKind kind, FormKey record, IReadOnlyList<MergeVersion<object>> chain, Dictionary<MergeVersion<object>, ListFields?> fields)
    {
        var winner = chain[^1];
        var entries = kind.Level is { } level ? ListMerge.Of(chain, kind.Form, level) : InventoryMerge.Of(chain, kind.Form);
        var merged = kind.Fields is null ? null : ListMerge.Fields(chain, v => fields[v]!);
        if (entries.SequenceEqual(winner.Entries) && Equals(merged, fields[winner]))
        {
            return null;
        }
        var had = winner.Entries.Select(kind.Form).ToHashSet();
        var has = entries.Select(kind.Form).ToHashSet();
        return new(record, kind, winner.Plugin, entries, merged, [.. has.Where(f => !had.Contains(f))], [.. had.Where(f => !has.Contains(f))]);
    }

    private static List<(MergeKind, FormKey)> Keys(PluginReader reader, Plugin plugin, IReadOnlyList<MergeKind> kinds)
    {
        using var mod = reader.Open(plugin.ModKey);
        return [.. kinds.SelectMany(k => mod.EnumerateMajorRecords(k.Getter).Select(r => (k, r.FormKey)))];
    }

    private static Read Versions(PluginReader reader, Plugin plugin, int order, IReadOnlyList<MergeKind> kinds, HashSet<(MergeKind, FormKey)> wanted, BashTags tags)
    {
        using var mod = reader.Open(plugin.ModKey);
        List<(MergeKind, FormKey, IReadOnlyList<object>, ListFields?)> records = [];
        foreach (var kind in kinds)
        {
            foreach (var record in mod.EnumerateMajorRecords(kind.Getter).Where(r => wanted.Contains((kind, r.FormKey))))
            {
                records.Add((kind, record.FormKey, kind.Entries(record), kind.Fields?.Invoke(record)));
            }
        }
        return new(order, plugin.ModKey, mod.MasterReferences.Select(m => m.Master).ToHashSet(), records.Count > 0 ? tags.For(mod) : new HashSet<string>(), records);
    }
}
