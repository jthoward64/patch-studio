// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>Records active plugins carry unchanged from a master.</summary>
public static class IdenticalRecords
{
    /// <summary>
    /// Compares each record a plugin takes from its masters with one master's version, keeping those another plugin loading between the two also holds;
    /// a plugin that cannot be read, and a master that cannot, are left out.
    /// </summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="kinds">The record types, listed and placed, that name a record's type.</param>
    /// <param name="full">Compare with the last of the plugin's masters in load order that has the record; otherwise only with the plugin that adds it.</param>
    /// <returns>In load order, then each plugin's own order.</returns>
    public static IReadOnlyList<IdenticalRecord> Of(GameData data, IReadOnlyList<RecordKind> kinds, bool full)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(kinds);
        var reader = new PluginReader(data);
        var comparison = OverrideComparison.For(data.Source.Release);
        IReadOnlyList<Plugin> active = [.. data.LoadOrder.Active];
        var position = active.Select((p, i) => (p.ModKey, i)).ToDictionary(p => p.ModKey, p => p.i);
        var takes = active.AsParallel().AsOrdered().Select(p => Untrusted.Try(() => Takes(p, reader))).ToList();
        var masters = active.Select(p => p.Masters.Where(position.ContainsKey).Select(m => active[position[m]].ModKey).OrderByDescending(m => position[m]).ToList()).ToList();
        bool Counts(FormKey record, ModKey master) => full || record.ModKey == master;

        // each master's headers read once for the records some plugin counting it takes, then the master walked once for those it is the one compared with
        var wanted = new Dictionary<ModKey, Dictionary<FormKey, Type>>();
        foreach (var (at, take) in takes.Index().Where(t => t.Item is not null))
        {
            foreach (var master in masters[at])
            {
                foreach (var (record, type) in take!.Own.Where(t => Counts(t.Key, master)))
                {
                    (wanted.TryGetValue(master, out var asked) ? asked : wanted[master] = [])[record] = type;
                }
            }
        }
        var held = wanted.AsParallel()
            .Select(w => (Master: w.Key, Has: Untrusted.Try(() => Present(w.Key, w.Value, reader))))
            .Where(w => w.Has is not null)
            .ToDictionary(w => w.Master, w => w.Has!);
        var compared = new Dictionary<ModKey, List<(int Plugin, FormKey Record)>>();
        foreach (var (at, take) in takes.Index().Where(t => t.Item is not null))
        {
            foreach (var record in take!.Own.Keys)
            {
                if (masters[at].FirstOrDefault(m => Counts(record, m) && held.TryGetValue(m, out var has) && has.Contains(record)) is { IsNull: false } master)
                {
                    (compared.TryGetValue(master, out var list) ? list : compared[master] = []).Add((at, record));
                }
            }
        }
        var same = new ConcurrentBag<(int Plugin, IdenticalRecord Found)>();
        compared.AsParallel().ForAll(c => _ = Untrusted.Run(() => Compare(c.Key, c.Value, active, wanted[c.Key], reader, comparison, kinds, same)));

        var found = same.Select(s => s.Found.Record).ToHashSet();
        var holders = new Dictionary<FormKey, List<int>>();
        foreach (var (at, take) in takes.Index().Where(t => t.Item is not null))
        {
            foreach (var record in take!.All.Where(found.Contains))
            {
                (holders.TryGetValue(record, out var list) ? list : holders[record] = []).Add(at);
            }
        }
        return
        [
            .. same.OrderBy(s => s.Plugin).ThenBy(s => takes[s.Plugin]!.Order[s.Found.Record]).Select(s => s.Found)
                .Where(f => holders[f.Record].Any(at => at > position[f.Master] && at < position[f.Plugin])),
        ];
    }

    private static Take Takes(Plugin plugin, PluginReader reader)
    {
        using var mod = reader.Open(plugin.ModKey);
        var overrides = mod.EnumerateMajorRecords().Where(r => r.FormKey.ModKey != plugin.ModKey).ToList();
        var own = overrides.Where(r => !r.IsDeleted).ToList();
        return new(
            own.ToDictionary(r => r.FormKey, r => r.Registration.GetterType),
            own.Select((r, i) => (r.FormKey, i)).ToDictionary(r => r.FormKey, r => r.i),
            [.. overrides.Select(r => r.FormKey)]);
    }

    // from headers, so a version Mutagen cannot read still stops the record at its master
    private static HashSet<FormKey> Present(ModKey master, Dictionary<FormKey, Type> asked, PluginReader reader) =>
        [.. reader.Headers(master).Where(r => asked.TryGetValue(r.FormKey, out var type) && RecordSignatures.Of(type) == r.Type).Select(r => r.FormKey)];

    private static bool Compare(
        ModKey master, List<(int Plugin, FormKey Record)> records, IReadOnlyList<Plugin> active, Dictionary<FormKey, Type> wanted, PluginReader reader,
        OverrideComparison comparison, IReadOnlyList<RecordKind> kinds, ConcurrentBag<(int Plugin, IdenticalRecord Found)> same)
    {
        using var mod = reader.Open(master);
        var versions = Versions(mod, records.Select(r => r.Record).Distinct().ToDictionary(r => r, r => wanted[r]), kinds).ToDictionary(v => v.FormKey);
        records.GroupBy(r => r.Plugin).AsParallel().ForAll(group => _ = Untrusted.Run(() =>
        {
            var keys = group.Select(r => r.Record).ToHashSet();
            var plugin = active[group.Key];
            using var own = reader.Open(plugin.ModKey);
            foreach (var record in own.EnumerateMajorRecords().Where(r => !r.IsDeleted && keys.Remove(r.FormKey)))
            {
                if (comparison.Same(record, versions[record.FormKey]))
                {
                    same.Add((group.Key, new IdenticalRecord(plugin.ModKey, record.FormKey, RecordTypeNames.Of(record, kinds), master)));
                }
            }
            return true;
        }));
        return true;
    }

    /// <returns>The master's versions of the records asked for, each only of the type asked for.</returns>
    private static IEnumerable<IMajorRecordGetter> Versions(IModGetter mod, Dictionary<FormKey, Type> asked, IReadOnlyList<RecordKind> kinds) =>
        asked.Values.Distinct().SelectMany(type =>
            (kinds.FirstOrDefault(k => k.Getter == type) is { } kind ? kind.In(mod) : mod.EnumerateMajorRecords(type))
                .Where(v => asked.TryGetValue(v.FormKey, out var askedType) && askedType == type));

    /// <param name="Own">The records the plugin keeps from its masters, with their type.</param>
    /// <param name="Order">The plugin's order of them.</param>
    /// <param name="All">Every record it takes from its masters, deleted ones too.</param>
    private sealed record Take(Dictionary<FormKey, Type> Own, Dictionary<FormKey, int> Order, IReadOnlyList<FormKey> All);
}
