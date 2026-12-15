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
                foreach (var (kind, keys) in wanted)
                {
                    foreach (var record in kind.In(mod).Where(r => keys.Contains(r.FormKey)))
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
            }
        });
    }

    /// <summary>A record read before, if it was kept.</summary>
    internal IMajorRecordGetter? Find(FormKey key) => _records.GetValueOrDefault(key);

    /// <summary>Whether a record has been read, kept or not.</summary>
    internal bool Tried(FormKey key) => _records.ContainsKey(key) || _unread.ContainsKey(key);
}
