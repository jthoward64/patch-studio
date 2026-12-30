// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>One record's versions across the active plugins, in load order.</summary>
/// <param name="Kind">What the record was read as.</param>
/// <param name="Record">The record.</param>
/// <param name="Versions">What each plugin holding it gives, with what was read of that plugin.</param>
internal sealed record OverrideChain<TKind, TPlugin, TValue>(TKind Kind, FormKey Record, IReadOnlyList<(TPlugin Plugin, TValue Value)> Versions);

/// <summary>Reads the override chains of records many active plugins hold, reading each plugin's record headers to count, then opening those holding a wanted record to read it.</summary>
internal static class OverrideChains
{
    /// <summary>The chains of the kinds' records that at least <paramref name="least"/> active plugins hold; a plugin that cannot be read is left out.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="kinds">What to read.</param>
    /// <param name="getter">The getter type a kind's records are enumerated as.</param>
    /// <param name="least">The fewest versions a chain has.</param>
    /// <param name="plugin">What is read of a plugin holding a wanted record, while it is open.</param>
    /// <param name="read">What is read of one version, while its plugin is open.</param>
    /// <param name="holders">Whether a record is read, given the plugins holding it in load order; every record with enough versions when null.</param>
    /// <param name="only">The one record to read, with the plugins holding it; every record when null.</param>
    public static IReadOnlyList<OverrideChain<TKind, TPlugin, TValue>> Of<TKind, TPlugin, TValue>(
        GameData data, IReadOnlyList<TKind> kinds, Func<TKind, Type> getter, int least, Func<IModGetter, TPlugin> plugin, Func<TKind, IMajorRecordGetter, TValue> read,
        Func<IReadOnlyList<ModKey>, bool>? holders = null, RecordSummary? only = null)
        where TKind : notnull
    {
        ArgumentNullException.ThrowIfNull(data);
        if (kinds.Count == 0)
        {
            return [];
        }
        var reader = new PluginReader(data);
        var active = data.LoadOrder.Active.Where(p => only?.Overrides.Contains(p.ModKey) is not false).ToList();
        // read into an array and counted on one thread: a parallel GroupBy holds pool threads until every partition has one
        var keys = new List<(TKind Kind, FormKey Record)>[active.Count];
        Parallel.For(0, active.Count, i => keys[i] = Untrusted.Run(() => Keys(reader, active[i], kinds, getter)).TryGet(out var read, out _) ? [.. read.Where(k => only is null || k.Item2 == only.FormKey)] : []);
        var wanted = Wanted(keys, least, holders is null ? null : h => holders([.. h.Select(i => active[i].ModKey)]));
        if (wanted.Count == 0)
        {
            return [];
        }
        var reads = new List<(TKind Kind, FormKey Record, TPlugin Plugin, TValue Value)>[active.Count];
        Parallel.For(0, active.Count, i => reads[i] = Untrusted.Run(() => Versions(reader, active[i], kinds, getter, wanted, plugin, read)).TryGet(out var versions, out _) ? versions : []);
        return
        [
            .. reads.SelectMany(r => r)
                .GroupBy(v => (v.Kind, v.Record))
                .Where(c => c.Count() >= least)
                .Select(c => new OverrideChain<TKind, TPlugin, TValue>(c.Key.Kind, c.Key.Record, [.. c.Select(v => (v.Plugin, v.Value))])),
        ];
    }

    // the records enough plugins hold, given what each holds in load order
    private static HashSet<(TKind, FormKey)> Wanted<TKind>(List<(TKind Kind, FormKey Record)>[] keys, int least, Func<List<int>, bool>? holders)
        where TKind : notnull
    {
        var counts = new Dictionary<(TKind, FormKey), int>();
        foreach (var key in keys.SelectMany(k => k))
        {
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }
        var enough = counts.Where(c => c.Value >= least).ToDictionary(c => c.Key, c => new List<int>(c.Value));
        if (holders is not null)
        {
            for (var i = 0; i < keys.Length; i++)
            {
                foreach (var key in keys[i])
                {
                    enough.GetValueOrDefault(key)?.Add(i);
                }
            }
        }
        return [.. enough.Where(e => holders?.Invoke(e.Value) is not false).Select(e => e.Key)];
    }

    private static List<(TKind, FormKey)> Keys<TKind>(PluginReader reader, Plugin plugin, IReadOnlyList<TKind> kinds, Func<TKind, Type> getter)
    {
        var bySignature = kinds.ToLookup(k => RecordSignatures.Of(getter(k)));
        return [.. reader.Headers(plugin.ModKey).SelectMany(r => bySignature[r.Type].Select(k => (k, r.FormKey))).Distinct()];
    }

    private static List<(TKind Kind, FormKey Record, TPlugin Plugin, TValue Value)> Versions<TKind, TPlugin, TValue>(
        PluginReader reader, Plugin plugin, IReadOnlyList<TKind> kinds, Func<TKind, Type> getter, HashSet<(TKind, FormKey)> wanted,
        Func<IModGetter, TPlugin> readPlugin, Func<TKind, IMajorRecordGetter, TValue> read)
    {
        using var mod = reader.Open(plugin.ModKey);
        var found = kinds.SelectMany(k => mod.EnumerateMajorRecords(getter(k)).Where(r => wanted.Contains((k, r.FormKey))).Select(r => (Kind: k, Record: r))).ToList();
        if (found.Count == 0)
        {
            return [];
        }
        var of = readPlugin(mod);
        return [.. found.Select(f => (f.Kind, f.Record.FormKey, of, read(f.Kind, f.Record)))];
    }
}
