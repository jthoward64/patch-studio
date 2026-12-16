// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.Patchers.Kit;

/// <summary>Values worked out once and shared while something still holds them; one nothing holds any more is let go and worked out again when next
/// asked for.</summary>
public sealed class HeldMemo<TKey>
    where TKey : notnull
{
    private readonly ConcurrentDictionary<TKey, WeakReference<object>> _held = new();
    private readonly Lock _sweeping = new();

    // the count past which entries let go are swept out
    private int _sweepAt = 256;

    /// <summary>How many values are kept, some perhaps let go but not yet swept out.</summary>
    public int Count => _held.Count;

    /// <summary>The value held for the key, else what make gives, kept for as long as the caller or another holds it.</summary>
    public T Of<T>(TKey key, Func<T> make)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(make);
        if (_held.TryGetValue(key, out var known) && known.TryGetTarget(out var value))
        {
            return (T)value;
        }
        var made = make();
        var kept = _held.AddOrUpdate(key, _ => new WeakReference<object>(made), (_, old) => old.TryGetTarget(out var alive) && alive is not null ? old : new WeakReference<object>(made));
        Sweep();
        return kept.TryGetTarget(out var shared) ? (T)shared : made;
    }

    private void Sweep()
    {
        if (_held.Count <= Volatile.Read(ref _sweepAt))
        {
            return;
        }
        lock (_sweeping)
        {
            foreach (var (key, value) in _held)
            {
                if (!value.TryGetTarget(out _))
                {
                    _held.TryRemove(new KeyValuePair<TKey, WeakReference<object>>(key, value));
                }
            }
            Volatile.Write(ref _sweepAt, Math.Max(256, _held.Count * 2));
        }
    }
}
