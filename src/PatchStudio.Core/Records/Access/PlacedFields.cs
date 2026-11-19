// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Noggog;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records.Access;

/// <summary>A placed reference's position, rotation and scale, an axis at a time.</summary>
internal static class PlacedFields
{
    /// <param name="members">The reference type's members.</param>
    /// <param name="position">Reads the position; null for a reference without one, which is at the origin.</param>
    /// <param name="setPosition">Writes the position.</param>
    /// <param name="rotation">Reads the rotation; null for a reference without one.</param>
    /// <param name="setRotation">Writes the rotation.</param>
    /// <param name="scale">Reads the scale; null for a reference at its base's size.</param>
    /// <param name="setScale">Writes the scale.</param>
    public static void Add<TGetter, TSetter>(
        FieldTable.Members<TGetter, TSetter> members,
        Func<TGetter, P3Float?> position,
        Action<TSetter, P3Float> setPosition,
        Func<TGetter, P3Float?> rotation,
        Action<TSetter, P3Float> setRotation,
        Func<TGetter, float?> scale,
        Action<TSetter, float> setScale)
        where TGetter : class, IMajorRecordGetter
        where TSetter : class, TGetter, IMajorRecord
    {
        Axes(members, [RecordField.PositionX, RecordField.PositionY, RecordField.PositionZ], position, setPosition);
        Axes(members, [RecordField.RotationX, RecordField.RotationY, RecordField.RotationZ], rotation, setRotation);
        members.Add(RecordField.Scale, r => scale(r) ?? 1, (r, v) => setScale(r, (float)v));
    }

    private static void Axes<TGetter, TSetter>(FieldTable.Members<TGetter, TSetter> members, RecordField[] xyz, Func<TGetter, P3Float?> get, Action<TSetter, P3Float> set)
        where TGetter : class, IMajorRecordGetter
        where TSetter : class, TGetter, IMajorRecord
    {
        members
            .Add(xyz[0], r => get(r)?.X ?? 0, (r, v) => set(r, (get(r) ?? default) with { X = (float)v }))
            .Add(xyz[1], r => get(r)?.Y ?? 0, (r, v) => set(r, (get(r) ?? default) with { Y = (float)v }))
            .Add(xyz[2], r => get(r)?.Z ?? 0, (r, v) => set(r, (get(r) ?? default) with { Z = (float)v }));
    }
}
