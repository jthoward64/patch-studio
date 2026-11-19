// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace PatchStudio.Core.Caching;

/// <summary>A cache bounded by size in two generations: once the newer has been charged <c>limit</c> bytes it becomes the older and the older is let go.</summary>
/// <remarks>An entry found in the older moves to the newer without being charged again, so what is used keeps surviving.</remarks>
/// <param name="limit">The bytes a generation holds before it is replaced.</param>
/// <param name="comparer">Compares keys; the default when null.</param>
public sealed class ByteGenerations<TKey, TValue>(long limit, IEqualityComparer<TKey>? comparer = null)
    where TKey : notnull
{
    private readonly Lock _swap = new();
    private ConcurrentDictionary<TKey, TValue> _newer = new(comparer);
    private ConcurrentDictionary<TKey, TValue> _older = new(comparer);
    private long _bytes;

    public bool TryGet(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        if (_newer.TryGetValue(key, out value))
        {
            return true;
        }
        if (_older.TryGetValue(key, out value))
        {
            value = _newer.GetOrAdd(key, value);
            return true;
        }
        return false;
    }

    /// <returns>The entry kept for the key: this value, or the one already there.</returns>
    public TValue GetOrAdd(TKey key, TValue value) => TryGet(key, out var kept) ? kept : _newer.GetOrAdd(key, value);

    /// <summary>Lets the key's entry go, if it is still this value.</summary>
    public void Remove(TKey key, TValue value)
    {
        var entry = KeyValuePair.Create(key, value);
        _newer.TryRemove(entry);
        _older.TryRemove(entry);
    }

    /// <summary>Counts an entry's bytes against the newer generation, replacing it once full.</summary>
    public void Charge(long bytes)
    {
        if (Interlocked.Add(ref _bytes, bytes) <= limit)
        {
            return;
        }
        lock (_swap)
        {
            if (Interlocked.Read(ref _bytes) > limit)
            {
                (_older, _newer) = (_newer, new(comparer));
                Interlocked.Exchange(ref _bytes, 0);
            }
        }
    }
}
