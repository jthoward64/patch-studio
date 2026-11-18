// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Caching;

/// <summary>Values read in the background, kept in <see cref="ByteGenerations{TKey, TValue}"/> by the bytes each takes once read.</summary>
/// <param name="limit">The bytes each of the two generations holds.</param>
/// <param name="bytes">What a value takes.</param>
/// <param name="comparer">How keys compare.</param>
public sealed class TaskGenerations<TKey, TValue>(long limit, Func<TValue, long> bytes, IEqualityComparer<TKey>? comparer = null)
    where TKey : notnull
{
    private readonly ByteGenerations<TKey, Lazy<Task<TValue>>> _kept = new(limit, comparer);

    /// <summary>The key's value, read once while it is kept; a read that failed is kept failed.</summary>
    public Task<TValue> Get(TKey key, Func<TKey, Task<TValue>> read)
    {
        if (_kept.TryGet(key, out var found))
        {
            return found.Value;
        }
        var made = new Lazy<Task<TValue>>(() => read(key));
        var kept = _kept.GetOrAdd(key, made);
        if (ReferenceEquals(kept, made))
        {
            var task = made.Value;
            if (task.IsCompleted)
            {
                Charge(task);
            }
            else
            {
                _ = task.ContinueWith(Charge, TaskScheduler.Default);
            }
        }
        return kept.Value;
    }

    private void Charge(Task<TValue> read) => _kept.Charge(read.IsCompletedSuccessfully ? bytes(read.Result) : 0);
}
