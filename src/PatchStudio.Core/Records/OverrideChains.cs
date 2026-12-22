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
    public static IReadOnlyList<OverrideChain<TKind, TPlugin, TValue>> Of<TKind, TPlugin, TValue>(
        GameData data, IReadOnlyList<TKind> kinds, Func<TKind, Type> getter, int least, Func<IModGetter, TPlugin> plugin, Func<TKind, IMajorRecordGetter, TValue> read,
        Func<IReadOnlyList<ModKey>, bool>? holders = null)
        where TKind : notnull
    {
        ArgumentNullException.ThrowIfNull(data);
        if (kinds.Count == 0)
        {
            return [];
        }
        var reader = new PluginReader(data);
        var active = data.LoadOrder.Active.ToList();
        var wanted = active.Select((p, i) => (p, i)).AsParallel()
            .SelectMany(x => Untrusted.Run(() => Keys(reader, x.p, kinds, getter)).TryGet(out var keys, out _) ? keys.Select(k => (Key: k, Order: x.i)) : [])
            .GroupBy(k => k.Key)
            .Where(g => g.Count() >= least && holders?.Invoke([.. g.OrderBy(h => h.Order).Select(h => active[h.Order].ModKey)]) is not false)
            .Select(g => g.Key).ToHashSet();
        if (wanted.Count == 0)
        {
            return [];
        }
        var reads = active.Select((p, i) => (p, i)).AsParallel()
            .Select(x => Untrusted.Run(() => Versions(reader, x.p, x.i, kinds, getter, wanted, plugin, read)).TryGet(out var versions, out _) ? versions : null)
            .OfType<(int Order, List<(TKind Kind, FormKey Record, TPlugin Plugin, TValue Value)> Records)>()
            .OrderBy(r => r.Order).ToList();
        return
        [
            .. reads.SelectMany(r => r.Records)
                .GroupBy(v => (v.Kind, v.Record))
                .Where(c => c.Count() >= least)
                .Select(c => new OverrideChain<TKind, TPlugin, TValue>(c.Key.Kind, c.Key.Record, [.. c.Select(v => (v.Plugin, v.Value))])),
        ];
    }

    private static List<(TKind, FormKey)> Keys<TKind>(PluginReader reader, Plugin plugin, IReadOnlyList<TKind> kinds, Func<TKind, Type> getter)
    {
        var bySignature = kinds.ToLookup(k => RecordSignatures.Of(getter(k)));
        return [.. reader.Headers(plugin.ModKey).SelectMany(r => bySignature[r.Type].Select(k => (k, r.FormKey))).Distinct()];
    }

    private static (int Order, List<(TKind Kind, FormKey Record, TPlugin Plugin, TValue Value)> Records)? Versions<TKind, TPlugin, TValue>(
        PluginReader reader, Plugin plugin, int order, IReadOnlyList<TKind> kinds, Func<TKind, Type> getter, HashSet<(TKind, FormKey)> wanted,
        Func<IModGetter, TPlugin> readPlugin, Func<TKind, IMajorRecordGetter, TValue> read)
    {
        using var mod = reader.Open(plugin.ModKey);
        var found = kinds.SelectMany(k => mod.EnumerateMajorRecords(getter(k)).Where(r => wanted.Contains((k, r.FormKey))).Select(r => (Kind: k, Record: r))).ToList();
        if (found.Count == 0)
        {
            return null;
        }
        var of = readPlugin(mod);
        return (order, [.. found.Select(f => (f.Kind, f.Record.FormKey, of, read(f.Kind, f.Record)))]);
    }
}
