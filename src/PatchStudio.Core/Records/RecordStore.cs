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

    public RecordStore(GameData data)
        : this(data, r => r.DeepCopy())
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
        Parallel.ForEach(wanted.Where(r => !_records.ContainsKey(r.FormKey)).GroupBy(r => r.Plugin), group =>
        {
            var keys = group.Select(r => r.FormKey).ToHashSet();
            using var mod = _reader.Open(group.Key);
            foreach (var record in mod.EnumerateMajorRecords(kind.Getter).Where(r => keys.Contains(r.FormKey)))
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
        });
        return wanted.Where(r => _records.ContainsKey(r.FormKey)).ToDictionary(r => r.FormKey, r => _records[r.FormKey]);
    }
}
