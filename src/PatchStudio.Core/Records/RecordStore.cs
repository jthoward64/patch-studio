// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Exceptions;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>A modlist's winning records, read on demand and kept as in-memory copies.</summary>
public sealed class RecordStore
{
    private readonly PluginReader _reader;
    private readonly Func<IMajorRecordGetter, IMajorRecordGetter> _copy;
    private readonly ConcurrentDictionary<FormKey, IMajorRecordGetter> _records = [];

    // read but not kept: missing from the winning plugin, or with a field Mutagen cannot read
    private readonly ConcurrentDictionary<FormKey, byte> _unread = [];

    // the keywords winning plugins give records read for those alone, which plugins never change while the modlist is open
    private readonly ConcurrentDictionary<FormKey, FormKey[]> _keywords = [];

    // held while a plugin is read, so two threads wanting its records read it once
    private readonly ConcurrentDictionary<ModKey, Lock> _plugins = [];

    public RecordStore(GameData data)
        : this(data, RecordCopy.WithoutChildren)
    {
    }

    /// <param name="data">The modlist's data.</param>
    /// <param name="copy">Copies a record out of its plugin.</param>
    internal RecordStore(GameData data, Func<IMajorRecordGetter, IMajorRecordGetter> copy) => (_reader, _copy) = (new PluginReader(data), copy);

    /// <summary>The winning copies of the records, reading each plugin involved once.</summary>
    /// <returns>Every record found; one missing from its winning plugin, or with a field Mutagen cannot read, is left out.</returns>
    public IReadOnlyDictionary<FormKey, IMajorRecordGetter> Get(RecordKind kind, IEnumerable<RecordSummary> records)
    {
        var wanted = records.ToList();
        Read(kind, wanted);
        return wanted.Where(r => _records.ContainsKey(r.FormKey)).ToDictionary(r => r.FormKey, r => _records[r.FormKey]);
    }

    /// <summary>Reads the records not read before, each plugin involved once.</summary>
    internal void Read(RecordKind kind, IEnumerable<RecordSummary> records) => Read([(kind, records)]);

    /// <summary>Reads the records of several types not read before, each plugin involved opened once for all of them.</summary>
    internal void Read(IEnumerable<(RecordKind Kind, IEnumerable<RecordSummary> Records)> byKind)
    {
        List<(RecordKind Kind, RecordSummary Record)> untried = [.. byKind.SelectMany(k => k.Records.Where(r => !Tried(r.FormKey)).Select(r => (k.Kind, r)))];
        if (untried.Count == 0)
        {
            return;
        }
        Parallel.ForEach(untried.GroupBy(r => r.Record.Plugin), group =>
        {
            lock (_plugins.GetOrAdd(group.Key, _ => new Lock()))
            {
                List<(RecordKind Kind, HashSet<FormKey> Keys)> wanted =
                [
                    .. group.GroupBy(r => r.Kind).Select(k => (k.Key, k.Select(r => r.Record.FormKey).Where(f => !Tried(f)).ToHashSet())).Where(k => k.Item2.Count > 0),
                ];
                if (wanted.Count == 0)
                {
                    return;
                }
                using var mod = _reader.Open(group.Key);
                // walked in order, the records found copied in parallel, as most of a large list's records sit in one plugin
                List<IMajorRecordGetter> found = [.. wanted.SelectMany(w => w.Kind.In(mod).Where(r => w.Keys.Contains(r.FormKey)))];
                Parallel.ForEach(found, record =>
                {
                    try
                    {
                        _records[record.FormKey] = _copy(record);
                    }
                    catch (RecordException)
                    {
                        // copying reads every field, and Mutagen leaves some Fallout 4 object template properties unread
                    }
                });
                foreach (var key in wanted.SelectMany(w => w.Keys).Where(k => !_records.ContainsKey(k)))
                {
                    _unread.TryAdd(key, 0);
                }
            }
        });
    }

    /// <summary>The keywords the winning plugins give records of several types, read without copying the records, each plugin involved opened once.</summary>
    /// <returns>Each record's keywords; none for one missing from its winning plugin or with a field Mutagen cannot read.</returns>
    internal IReadOnlyDictionary<FormKey, FormKey[]> Keywords(IEnumerable<(RecordKind Kind, IEnumerable<RecordSummary> Records)> byKind)
    {
        List<(RecordKind Kind, RecordSummary Record)> wanted = [.. byKind.SelectMany(k => k.Records.Select(r => (k.Kind, r)))];
        Parallel.ForEach(wanted.Where(r => !_keywords.ContainsKey(r.Record.FormKey) && !_records.ContainsKey(r.Record.FormKey)).GroupBy(r => r.Record.Plugin), group =>
        {
            lock (_plugins.GetOrAdd(group.Key, _ => new Lock()))
            {
                List<(RecordKind Kind, HashSet<FormKey> Keys)> unread =
                [
                    .. group.GroupBy(r => r.Kind).Select(k => (k.Key, k.Select(r => r.Record.FormKey).Where(f => !_keywords.ContainsKey(f)).ToHashSet())).Where(k => k.Item2.Count > 0),
                ];
                if (unread.Count == 0)
                {
                    return;
                }
                using var mod = _reader.Open(group.Key);
                foreach (var (kind, keys) in unread)
                {
                    foreach (var record in kind.In(mod).Where(r => keys.Contains(r.FormKey)))
                    {
                        try
                        {
                            _keywords[record.FormKey] = RecordKeywords.Of(record)?.ToArray() ?? [];
                        }
                        catch (RecordException)
                        {
                            // as for a copy, Mutagen leaves some Fallout 4 object template properties unread
                        }
                    }
                }
            }
        });
        return wanted.ToDictionary(
            r => r.Record.FormKey,
            r => _keywords.TryGetValue(r.Record.FormKey, out var keywords) ? keywords
                : _records.TryGetValue(r.Record.FormKey, out var copy) ? RecordKeywords.Of(copy)?.ToArray() ?? [] : []);
    }

    /// <summary>A record read before, if it was kept.</summary>
    internal IMajorRecordGetter? Find(FormKey key) => _records.GetValueOrDefault(key);

    /// <summary>Whether a record has been read, kept or not.</summary>
    internal bool Tried(FormKey key) => _records.ContainsKey(key) || _unread.ContainsKey(key);
}
