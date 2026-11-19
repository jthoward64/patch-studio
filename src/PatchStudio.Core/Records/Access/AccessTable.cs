// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records.Access;

/// <summary>How a game's record types hold the members Edits change: each read from its getter and, where it can be set, written on its setter.</summary>
/// <typeparam name="TKey">What names a member.</typeparam>
/// <typeparam name="TRead">What reading gives; its default where the record holds nothing.</typeparam>
/// <typeparam name="TWrite">What writing takes.</typeparam>
internal class AccessTable<TKey, TRead, TWrite>
    where TKey : struct, Enum
{
    private readonly List<Entry> _entries = [];
    private readonly ConcurrentDictionary<(Type Record, TKey Key), Entry?> _found = new();

    /// <summary>Starts the members of one record type; every member is added before the table is first asked.</summary>
    public Members<TGetter, TSetter> Of<TGetter, TSetter>()
        where TGetter : class, IMajorRecordGetter
        where TSetter : class, TGetter, IMajorRecord => new(this);

    /// <summary>Whether the record's type has the member.</summary>
    public bool Has(IMajorRecordGetter record, TKey key) => Find(record, key) is not null;

    /// <summary>The member's value; the default where the record's type has no such member.</summary>
    public TRead? Get(IMajorRecordGetter record, TKey key) => Find(record, key) is { } entry ? entry.Get(record) : default;

    public bool CanSet(IMajorRecordGetter record, TKey key) => Find(record, key)?.Set is not null;

    public void Set(IMajorRecord record, TKey key, TWrite value)
    {
        if (Find(record, key) is not { Set: { } set } entry)
        {
            throw new NotSupportedException($"{key} on {record.GetType().Name}");
        }
        set(record, entry.Store(value));
    }

    /// <summary>The value as setting the member stores it; as given where the record's type has no such member.</summary>
    public TWrite Stored(IMajorRecordGetter record, TKey key, TWrite value) => Find(record, key) is { } entry ? entry.Store(value) : value;

    private Entry? Find(IMajorRecordGetter record, TKey key) =>
        _found.GetOrAdd((record.GetType(), key), static (asked, entries) => entries.Find(e => EqualityComparer<TKey>.Default.Equals(e.Key, asked.Key) && e.Getter.IsAssignableFrom(asked.Record)), _entries);

    private sealed record Entry(TKey Key, Type Getter, Func<IMajorRecordGetter, TRead?> Get, Action<IMajorRecord, TWrite>? Set, Func<TWrite, TWrite> Store);

    /// <summary>The members of one record type.</summary>
    internal readonly struct Members<TGetter, TSetter>(AccessTable<TKey, TRead, TWrite> table)
        where TGetter : class, IMajorRecordGetter
        where TSetter : class, TGetter, IMajorRecord
    {
        /// <param name="key">The member.</param>
        /// <param name="get">Reads it.</param>
        /// <param name="set">Writes it, given what <paramref name="store"/> makes of the value; null for one that is only read.</param>
        /// <param name="store">What the member makes of a value it is given; null where it holds any as given.</param>
        public Members<TGetter, TSetter> Add(TKey key, Func<TGetter, TRead?> get, Action<TSetter, TWrite>? set = null, Func<TWrite, TWrite>? store = null)
        {
            table._entries.Add(new Entry(key, typeof(TGetter), r => get((TGetter)r), set is null ? null : (r, v) => set((TSetter)r, v), store ?? (v => v)));
            return this;
        }
    }
}
