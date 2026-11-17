// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Records;

/// <summary>Finds any record's winner by FormKey, cataloguing record types only as far as needed.</summary>
public sealed class RecordResolver(GameData data, IReadOnlyList<RecordKind> kinds)
{
    private readonly ConcurrentDictionary<RecordKind, Lazy<RecordCatalog>> _catalogs = [];
    private readonly RecordStore _store = new(data);

    public GameData Data => data;

    public IReadOnlyList<RecordKind> Kinds => kinds;

    /// <summary>The catalog for a record type, read once.</summary>
    public RecordCatalog Catalog(RecordKind kind) =>
        _catalogs.GetOrAdd(kind, k => new Lazy<RecordCatalog>(() => RecordCatalog.Read(data, k))).Value;

    /// <summary>The winning records of a type.</summary>
    public IReadOnlyDictionary<FormKey, IMajorRecordGetter> Records(RecordKind kind, IEnumerable<RecordSummary> records) =>
        _store.Get(kind, records);

    /// <param name="keys">The records wanted.</param>
    /// <param name="likely">Types to look in first, after those already catalogued.</param>
    /// <returns>Every record found, with its type; one in no active plugin is left out.</returns>
    public IReadOnlyDictionary<FormKey, ResolvedRecord> Resolve(IEnumerable<FormKey> keys, IEnumerable<RecordKind> likely)
    {
        // a record exists only while the plugin that creates it is active
        var active = data.LoadOrder.Active.Select(p => p.ModKey).ToHashSet();
        var missing = keys.Where(k => active.Contains(k.ModKey)).ToHashSet();
        var found = new Dictionary<FormKey, ResolvedRecord>();
        foreach (var kind in SearchOrder(likely))
        {
            if (missing.Count == 0)
            {
                break;
            }
            var summaries = Catalog(kind).Records.Where(r => missing.Contains(r.FormKey)).ToList();
            var plugins = summaries.ToDictionary(s => s.FormKey, s => s.Plugin);
            foreach (var (key, record) in _store.Get(kind, summaries))
            {
                found[key] = new ResolvedRecord(kind, record, plugins[key]);
                missing.Remove(key);
            }
        }
        return found;
    }

    private IEnumerable<RecordKind> SearchOrder(IEnumerable<RecordKind> likely) =>
        kinds.Where(_catalogs.ContainsKey).Concat(likely).Concat(kinds).Distinct();
}

/// <param name="Kind">The record's type.</param>
/// <param name="Record">The winning copy.</param>
/// <param name="Plugin">The plugin it comes from.</param>
public sealed record ResolvedRecord(RecordKind Kind, IMajorRecordGetter Record, ModKey Plugin);
