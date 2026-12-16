// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Mutagen.Bethesda.Plugins.Records;
using Noggog;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records.Access;

/// <summary>The numeric fields of one record type, each stored as the game's field holds it.</summary>
internal readonly struct FieldMembers<TGetter, TSetter>(AccessTable<RecordField, double?, double>.Members<TGetter, TSetter> members)
    where TGetter : class, IMajorRecordGetter
    where TSetter : class, TGetter, IMajorRecord
{
    /// <summary>Adds a field the game holds as a float.</summary>
    public FieldMembers<TGetter, TSetter> Add(RecordField key, Func<TGetter, double?> get, Action<TSetter, float> set)
    {
        members.Add(key, get, (r, v) => set(r, (float)v), v => (float)v);
        return this;
    }

    /// <summary>Adds a field the game holds as a whole number, which a value is rounded and held to the range of.</summary>
    /// <param name="key">The field.</param>
    /// <param name="get">Reads it.</param>
    /// <param name="set">Writes it; null for one that is only read.</param>
    public FieldMembers<TGetter, TSetter> Whole<T>(RecordField key, Func<TGetter, double?> get, Action<TSetter, T>? set = null)
        where T : IBinaryInteger<T>
    {
        members.Add(key, get, set is null ? null : (r, v) => set(r, T.CreateTruncating(v)), v => double.CreateTruncating(WholeNumber.Of<T>(v)));
        return this;
    }

    /// <summary>Adds a field no plugin holds, which a framework keeps in files of its own; it reads 0 and is not written.</summary>
    public FieldMembers<TGetter, TSetter> Kept(RecordField key)
    {
        members.Add(key, _ => 0, null, v => v);
        return this;
    }

    /// <summary>Adds a field the game holds as a whole percent, which a value is rounded and held from 0 to 100 for.</summary>
    public FieldMembers<TGetter, TSetter> Percent(RecordField key, Func<TGetter, Percent> get, Action<TSetter, Percent> set)
    {
        members.Add(key, r => Math.Round(get(r).Value * 100), (r, v) => set(r, BytePercent.Of(v)), v => Math.Clamp(Math.Round(v, MidpointRounding.AwayFromZero), 0, 100));
        return this;
    }
}
