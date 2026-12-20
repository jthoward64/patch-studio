// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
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
        var position = data.LoadOrder.Active.Select((p, i) => (p.ModKey, i)).ToDictionary(p => p.ModKey, p => p.i);
        var read = data.LoadOrder.Active.AsParallel().AsOrdered()
            .Select(p => Untrusted.Run(() => In(p, reader, comparison, position, kinds, full)).TryGet(out var found, out _) ? found : ([], []))
            .ToList();
        var wanted = read.SelectMany(r => r.Found).Select(f => f.Record).ToHashSet();
        var holders = new Dictionary<FormKey, List<int>>();
        foreach (var (order, (_, taken)) in read.Index())
        {
            foreach (var record in taken.Where(wanted.Contains))
            {
                (holders.TryGetValue(record, out var at) ? at : holders[record] = []).Add(order);
            }
        }
        return [.. read.SelectMany(r => r.Found).Where(f => holders[f.Record].Any(at => at > position[f.Master] && at < position[f.Plugin]))];
    }

    /// <returns>The records found the same, and every record the plugin takes from its masters.</returns>
    private static (List<IdenticalRecord> Found, List<FormKey> Taken) In(
        Plugin plugin, PluginReader reader, OverrideComparison comparison, Dictionary<ModKey, int> position, IReadOnlyList<RecordKind> kinds, bool full)
    {
        using var mod = reader.Open(plugin.ModKey);
        var overrides = mod.EnumerateMajorRecords().Where(r => r.FormKey.ModKey != plugin.ModKey).ToList();
        var taken = overrides.Where(r => !r.IsDeleted).ToDictionary(r => r.FormKey);
        List<(int Order, IdenticalRecord Found)> found = [];
        var order = taken.Keys.Select((k, i) => (k, i)).ToDictionary(k => k.k, k => k.i);
        foreach (var master in plugin.Masters.Where(position.ContainsKey).OrderByDescending(m => position[m]))
        {
            bool Counts(FormKey record) => full || record.ModKey == master;
            if (!taken.Keys.Any(Counts))
            {
                continue;
            }
            if (!Untrusted.Run(() => reader.Open(master)).TryGet(out var other, out _))
            {
                continue;
            }
            using (other)
            {
                foreach (var type in taken.Values.Where(r => Counts(r.FormKey)).Select(r => r.Registration.GetterType).Distinct().ToList())
                {
                    var versions = kinds.FirstOrDefault(k => k.Getter == type) is { } kind ? kind.In(other) : other.EnumerateMajorRecords(type);
                    foreach (var version in versions.Where(v => Counts(v.FormKey)))
                    {
                        if (!taken.Remove(version.FormKey, out var own))
                        {
                            continue;
                        }
                        if (comparison.Same(own, version))
                        {
                            found.Add((order[own.FormKey], new IdenticalRecord(plugin.ModKey, own.FormKey, RecordTypeNames.Of(own, kinds), master)));
                        }
                    }
                }
            }
        }
        return ([.. found.OrderBy(f => f.Order).Select(f => f.Found)], [.. overrides.Select(r => r.FormKey)]);
    }
}
