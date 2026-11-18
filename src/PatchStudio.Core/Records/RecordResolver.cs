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

    // a record exists only while the plugin that creates it is active
    private readonly Lazy<HashSet<ModKey>> _active = new(() => [.. data.LoadOrder.Active.Select(p => p.ModKey)]);

    public GameData Data => data;

    public IReadOnlyList<RecordKind> Kinds => kinds;

    /// <summary>The catalog for a record type, read once.</summary>
    public RecordCatalog Catalog(RecordKind kind) =>
        _catalogs.GetOrAdd(kind, k => new Lazy<RecordCatalog>(() => RecordCatalog.Read(data, k))).Value;

    /// <summary>Whether a form is a winning record of a type; null for a type the game does not list.</summary>
    public bool? IsRecordType(FormKey form, string recordType) =>
        kinds.FirstOrDefault(k => k.Name == recordType) is { } kind ? Catalog(kind).Find(form) is not null : null;

    /// <summary>The winning records of a type.</summary>
    public IReadOnlyDictionary<FormKey, IMajorRecordGetter> Records(RecordKind kind, IEnumerable<RecordSummary> records) =>
        _store.Get(kind, records);

    /// <param name="keys">The records wanted.</param>
    /// <param name="likely">Types to look in first, after those already catalogued.</param>
    /// <returns>Every record found, with its type; one in no active plugin is left out.</returns>
    public IReadOnlyDictionary<FormKey, ResolvedRecord> Resolve(IEnumerable<FormKey> keys, IEnumerable<RecordKind> likely) => Search(keys, SearchOrder(likely));

    /// <summary>As <see cref="Resolve"/>, looking only among the given types: a record of another type is left out rather than searched for.</summary>
    /// <param name="keys">The records wanted.</param>
    /// <param name="kinds">The only types to look in.</param>
    public IReadOnlyDictionary<FormKey, ResolvedRecord> ResolveAmong(IEnumerable<FormKey> keys, IEnumerable<RecordKind> kinds) => Search(keys, kinds);

    private Dictionary<FormKey, ResolvedRecord> Search(IEnumerable<FormKey> keys, IEnumerable<RecordKind> order)
    {
        var missing = keys.Where(k => _active.Value.Contains(k.ModKey)).ToHashSet();
        var found = new Dictionary<FormKey, ResolvedRecord>();
        foreach (var kind in order)
        {
            if (missing.Count == 0)
            {
                break;
            }
            var catalog = Catalog(kind);
            List<RecordSummary> summaries = [.. missing.Select(catalog.Find).OfType<RecordSummary>()];
            // a plugin is read through for any record of a kind, so everything of that kind it wins is kept from the same pass
            _store.Read(kind, summaries.Where(s => !_store.Tried(s.FormKey)).Select(s => s.Plugin).Distinct().SelectMany(catalog.WonBy));
            foreach (var summary in summaries)
            {
                if (_store.Find(summary.FormKey) is { } record)
                {
                    found[summary.FormKey] = new ResolvedRecord(kind, record, summary.Plugin);
                    missing.Remove(summary.FormKey);
                }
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
