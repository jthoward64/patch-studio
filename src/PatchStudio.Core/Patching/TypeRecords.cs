// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>The records of each type rules are limited to, each type listed once until <see cref="Forget"/>; safe to read from several threads.</summary>
/// <param name="ofType">The records of a type; null when no rule reaches records by type.</param>
internal sealed class TypeRecords(Func<string, IEnumerable<IRecordContext>>? ofType)
{
    // replaced whole on Forget, so a reader on another thread keeps the listings it started with
    private volatile Listing _current = new(ofType);

    /// <summary>Whether rules limited to types reach records.</summary>
    public bool Typed => ofType is not null;

    /// <summary>The listings as they stand, left as they are by <see cref="Forget"/>.</summary>
    public Listing Current => _current;

    /// <summary>The type's records, each with its index in the type's order.</summary>
    public IReadOnlyDictionary<FormKey, (IRecordContext Record, int Index)> Of(string type) => _current.Of(type);

    /// <summary>Lists every type again when next asked, such as once the records the project creates change.</summary>
    public void Forget() => _current = new(ofType);

    /// <summary>One generation of listings, each type listed once.</summary>
    internal sealed class Listing(Func<string, IEnumerable<IRecordContext>>? ofType)
    {
        private readonly ConcurrentDictionary<string, Lazy<Dictionary<FormKey, (IRecordContext Record, int Index)>>> _types = new(StringComparer.Ordinal);

        /// <summary>The type's records, each with its index in the type's order; a listing that fails is listed again when next asked.</summary>
        public IReadOnlyDictionary<FormKey, (IRecordContext Record, int Index)> Of(string type)
        {
            var listed = _types.TryGetValue(type, out var known) ? known : _types.GetOrAdd(type, t => new(() => List(t)));
            try
            {
                return listed.Value;
            }
            catch
            {
                _types.TryRemove(new KeyValuePair<string, Lazy<Dictionary<FormKey, (IRecordContext Record, int Index)>>>(type, listed));
                throw;
            }
        }

        private Dictionary<FormKey, (IRecordContext Record, int Index)> List(string type)
        {
            Dictionary<FormKey, (IRecordContext Record, int Index)> listed = [];
            foreach (var record in ofType?.Invoke(type) ?? [])
            {
                listed.TryAdd(record.FormKey, (record, listed.Count));
            }
            return listed;
        }
    }
}
