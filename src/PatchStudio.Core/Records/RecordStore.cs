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

    // held while a plugin's records of a type are read, so two threads wanting them read them once
    private readonly ConcurrentDictionary<(ModKey Plugin, string Type), Lock> _plugins = [];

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
        // a plugin and type at a time, so the types of one plugin holding most records are read in parallel
        Parallel.ForEach(untried.GroupBy(r => (r.Record.Plugin, r.Kind)), group =>
        {
            lock (_plugins.GetOrAdd((group.Key.Plugin, group.Key.Kind.Name), _ => new Lock()))
            {
                var keys = group.Select(r => r.Record.FormKey).Where(f => !Tried(f)).ToHashSet();
                if (keys.Count == 0)
                {
                    return;
                }
                using var mod = _reader.Open(group.Key.Plugin);
                foreach (var record in group.Key.Kind.In(mod).Where(r => keys.Contains(r.FormKey)))
                {
                    try
                    {
                        _records[record.FormKey] = _copy(record);
                    }
                    catch (RecordException)
                    {
                        // copying reads every field, and Mutagen leaves some Fallout 4 object template properties unread
                    }
                }
                foreach (var key in keys.Where(k => !_records.ContainsKey(k)))
                {
                    _unread.TryAdd(key, 0);
                }
            }
        });
    }

    /// <summary>The keywords the winning plugins give records of several types, read without copying the records.</summary>
    /// <returns>Each record's keywords; none for one missing from its winning plugin or with a field Mutagen cannot read.</returns>
    internal IReadOnlyDictionary<FormKey, FormKey[]> Keywords(IEnumerable<(RecordKind Kind, IEnumerable<RecordSummary> Records)> byKind)
    {
        List<(RecordKind Kind, RecordSummary Record)> wanted = [.. byKind.SelectMany(k => k.Records.Select(r => (k.Kind, r)))];
        Parallel.ForEach(wanted.Where(r => !_keywords.ContainsKey(r.Record.FormKey) && !_records.ContainsKey(r.Record.FormKey)).GroupBy(r => (r.Record.Plugin, r.Kind)), group =>
        {
            lock (_plugins.GetOrAdd((group.Key.Plugin, group.Key.Kind.Name), _ => new Lock()))
            {
                var keys = group.Select(r => r.Record.FormKey).Where(f => !_keywords.ContainsKey(f)).ToHashSet();
                if (keys.Count == 0)
                {
                    return;
                }
                using var mod = _reader.Open(group.Key.Plugin);
                foreach (var record in group.Key.Kind.In(mod).Where(r => keys.Contains(r.FormKey)))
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
