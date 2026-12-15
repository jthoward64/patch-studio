// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Records;

/// <summary>Finds any record's winner by FormKey, cataloguing record types only as far as needed.</summary>
/// <remarks>Placed references are found through a <see cref="ReferenceIndex"/>, never catalogued.</remarks>
public sealed class RecordResolver(GameData data, IReadOnlyList<RecordKind> kinds, string? referencesCache = null, string? linksCache = null)
{
    private readonly ConcurrentDictionary<RecordKind, Lazy<RecordCatalog>> _catalogs = [];
    private readonly Dictionary<string, RecordKind> _byName = kinds.ToDictionary(k => k.Name, StringComparer.Ordinal);
    private readonly RecordStore _store = new(data);
    private readonly ConcurrentDictionary<(string, RecordLink), Lazy<IReadOnlySet<FormKey>>> _linkValues = [];
    private readonly ConcurrentDictionary<(string, string), Lazy<ObjectModPropertyUse>> _propertyUses = [];
    private readonly Lazy<Task<ReferenceIndex>> _references = new(() => Task.Run(() => ReferenceIndexCache.Get(data, referencesCache)));

    // released with the resolver, through the mapping's own handles
    private readonly Lazy<Task<LinkIndex>> _links = new(() => Task.Run(() => LinkIndexCache.Get(
        data, [.. kinds, .. PatchStudio.Core.Records.PlacedKinds.For(data.Source.Release)], linksCache)));

    // a record exists only while the plugin that creates it is active
    private readonly Lazy<HashSet<ModKey>> _active = new(() => [.. data.LoadOrder.Active.Select(p => p.ModKey)]);

    public GameData Data => data;

    public IReadOnlyList<RecordKind> Kinds => kinds;

    /// <summary>The placed reference types, which <see cref="Kinds"/> leaves out.</summary>
    public IReadOnlyList<RecordKind> PlacedKinds { get; } = PatchStudio.Core.Records.PlacedKinds.For(data.Source.Release);

    /// <summary>The listed record type of a name; null for one the game does not list.</summary>
    public RecordKind? FindKind(string name) => _byName.GetValueOrDefault(name);

    /// <summary>The listed record type of a name the game is known to list.</summary>
    public RecordKind Kind(string name) => FindKind(name) ?? throw new KeyNotFoundException($"No record type {name}");

    /// <summary>The placed reference type of a name.</summary>
    public RecordKind PlacedKind(string name) => PlacedKinds.FirstOrDefault(k => k.Name == name) ?? throw new KeyNotFoundException($"No placed reference type {name}");

    /// <summary>The placed references by base object, read in the background the first time they are asked for.</summary>
    public Task<ReferenceIndex> ReferencesAsync() => _references.Value;

    /// <summary>The winning records by each form they link to, read in the background the first time they are asked for.</summary>
    public Task<LinkIndex> LinksAsync() => _links.Value;

    /// <summary>The catalog for a record type, read once.</summary>
    public RecordCatalog Catalog(RecordKind kind) =>
        _catalogs.GetOrAdd(kind, k => new Lazy<RecordCatalog>(() => RecordCatalog.Read(data, k))).Value;

    /// <summary>Reads the catalogs of the types not read yet together, each active plugin opened once for all of them.</summary>
    public void ReadCatalogs(IEnumerable<RecordKind> kinds)
    {
        List<RecordKind> missing = [.. kinds.Where(k => !_catalogs.ContainsKey(k))];
        if (missing.Count == 0)
        {
            return;
        }
        foreach (var (kind, catalog) in RecordCatalog.ReadAll(data, missing))
        {
            _catalogs.TryAdd(kind, new Lazy<RecordCatalog>(catalog));
        }
    }

    /// <summary>Whether a form is a winning record of a type; null for a type the game does not list.</summary>
    public bool? IsRecordType(FormKey form, string recordType) =>
        FindKind(recordType) is { } kind ? Catalog(kind).Find(form) is not null
        : PlacedKinds.Any(k => k.Name == recordType) ? ReferencesAsync().Result.Find(form)?.Kind == recordType
        : null;

    /// <summary>The forms a link holds across the winning records of a type, read once; null for a type the game does not list.</summary>
    public IReadOnlySet<FormKey>? LinkValues(string recordType, RecordLink link) =>
        FindKind(recordType) is { } kind
            ? _linkValues.GetOrAdd((recordType, link), _ => new Lazy<IReadOnlySet<FormKey>>(() =>
                Records(kind, Catalog(kind).Records).Values.Select(r => RecordReaders.Of(r).Link(r, link)).OfType<FormKey>().ToHashSet())).Value
            : null;

    /// <summary>How the winning Fallout 4 object mods of a type use a property name, read once.</summary>
    /// <param name="recordType">The mods' type, such as <c>WeaponModification</c>.</param>
    /// <param name="name">The property's name.</param>
    public ObjectModPropertyUse ObjectModPropertyUse(string recordType, string name) =>
        FindKind(recordType) is { } kind
            ? _propertyUses.GetOrAdd((recordType, name), _ => new Lazy<ObjectModPropertyUse>(() =>
            {
                // the mod types share one group, so a kind lists them all
                var used = Records(kind, Catalog(kind).Records).Values.Where(kind.Getter.IsInstanceOfType)
                    .SelectMany(r => RecordReaders.Of(r).ObjectModProperties(r) ?? []).Where(p => p.Name == name).ToList();
                var forms = used.Select(p => p.Form).OfType<FormKey>().Where(f => _active.Value.Contains(f.ModKey)).ToList();
                return new ObjectModPropertyUse(
                    [.. used.GroupBy(p => p.Type).OrderByDescending(g => g.Count()).Select(g => g.Key)],
                    [.. forms.GroupBy(f => KindOf(f)).Where(g => g.Key is not null).OrderByDescending(g => g.Count()).Select(g => g.Key!)]);
            })).Value
            : PatchStudio.Core.Records.ObjectModPropertyUse.None;

    // catalogued types first, so a form of a type already read never reads another
    private RecordKind? KindOf(FormKey form) =>
        kinds.OrderBy(k => !_catalogs.ContainsKey(k)).FirstOrDefault(k => Catalog(k).Find(form) is not null);

    /// <summary>The winning records of a type; null for a type the game does not list.</summary>
    public IReadOnlyList<FormKey>? FormsOf(string recordType) =>
        FindKind(recordType) is { } kind ? [.. Catalog(kind).Records.Select(r => r.FormKey)] : null;

    /// <summary>The winning records of a type.</summary>
    public IReadOnlyDictionary<FormKey, IMajorRecordGetter> Records(RecordKind kind, IEnumerable<RecordSummary> records) =>
        _store.Get(kind, records);

    /// <summary>The keywords the winning plugins give records of several types, read without copying the records.</summary>
    public IReadOnlyDictionary<FormKey, FormKey[]> Keywords(IEnumerable<(RecordKind Kind, IEnumerable<RecordSummary> Records)> byKind) => _store.Keywords(byKind);

    /// <summary>Reads records of several types ahead, each plugin involved opened once for all of them.</summary>
    public void Read(IEnumerable<(RecordKind Kind, IEnumerable<RecordSummary> Records)> byKind) => _store.Read(byKind);

    /// <param name="keys">The records wanted.</param>
    /// <param name="likely">Types to look in first, after those already catalogued.</param>
    /// <param name="types">The type each record was last found as, by name, looked in before any other for that record.</param>
    /// <returns>Every record found, with its type; one in no active plugin is left out.</returns>
    /// <remarks>
    /// Searches each record's given type, the types already catalogued and the likely ones, then every other type and placed references: placed
    /// references first once they have been read, last otherwise, so a project without them never reads them.
    /// </remarks>
    public IReadOnlyDictionary<FormKey, ResolvedRecord> Resolve(IEnumerable<FormKey> keys, IEnumerable<RecordKind> likely, IReadOnlyDictionary<FormKey, string>? types = null)
    {
        var wanted = keys.ToList();
        var found = new Dictionary<FormKey, ResolvedRecord>();
        foreach (var group in types is null ? [] : wanted.Where(types.ContainsKey).GroupBy(k => types[k], StringComparer.Ordinal))
        {
            if (FindKind(group.Key) is { } kind)
            {
                Add(found, Search(group, [kind]));
            }
            else if (PlacedKinds.Any(k => k.Name == group.Key))
            {
                Add(found, Placed(group));
            }
        }
        var first = Catalogued.Concat(likely).Distinct().ToList();
        Func<IEnumerable<FormKey>, IReadOnlyDictionary<FormKey, ResolvedRecord>>[] stages = _references.IsValueCreated
            ? [k => Search(k, first), Placed, k => Search(k, kinds.Except(first))]
            : [k => Search(k, first), k => Search(k, kinds.Except(first)), Placed];
        foreach (var stage in stages)
        {
            var missing = wanted.Where(k => !found.ContainsKey(k)).ToList();
            if (missing.Count == 0)
            {
                break;
            }
            Add(found, stage(missing));
        }
        return found;
    }

    /// <summary>The listed types whose catalogs have been read, in the game's order.</summary>
    internal IReadOnlyList<RecordKind> Catalogued => [.. kinds.Where(_catalogs.ContainsKey)];

    /// <summary>The placed references' winning records; one in no active plugin, or not placed, is left out.</summary>
    public IReadOnlyDictionary<FormKey, ResolvedRecord> Placed(IEnumerable<FormKey> keys)
    {
        var index = ReferencesAsync().Result;
        var found = new Dictionary<FormKey, ResolvedRecord>();
        foreach (var group in keys.Where(k => _active.Value.Contains(k.ModKey)).Select(index.Find).OfType<IndexedReference>().GroupBy(r => r.Kind))
        {
            var kind = PlacedKind(group.Key);
            foreach (var (key, record) in _store.Get(kind, [.. group.Select(r => r.Summary)]))
            {
                found[key] = new ResolvedRecord(kind, record, group.First(r => r.Reference == key).Overrides[^1]);
            }
        }
        return found;
    }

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

    private static void Add(Dictionary<FormKey, ResolvedRecord> found, IReadOnlyDictionary<FormKey, ResolvedRecord> more)
    {
        foreach (var (key, record) in more)
        {
            found[key] = record;
        }
    }
}

/// <param name="Kind">The record's type.</param>
/// <param name="Record">The winning copy.</param>
/// <param name="Plugin">The plugin it comes from.</param>
public sealed record ResolvedRecord(RecordKind Kind, IMajorRecordGetter Record, ModKey Plugin);
