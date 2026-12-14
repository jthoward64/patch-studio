// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>Elements read from a getter of type <typeparamref name="T"/>, which a record's top level reads from the record's own getter.</summary>
internal static class CsFields<T>
    where T : class
{
    public static CsField Text(string name, string? signature, Func<T, string?> read) => new CsTextField(name, signature, v => Of(v) is { } t ? read(t) : null);

    public static CsField Number(string name, string? signature, Func<T, long?> read) =>
        Text(name, signature, t => read(t)?.ToString(CultureInfo.InvariantCulture));

    /// <summary>A single precision float, with the six decimals xEdit's edit value gives it.</summary>
    public static CsField Float(string name, string? signature, Func<T, float?> read) =>
        Text(name, signature, t => read(t)?.ToString("F6", CultureInfo.InvariantCulture));

    /// <param name="name">Its name as xEdit gives it.</param>
    /// <param name="signature">The signature a path may name it by; null for one without.</param>
    /// <param name="read">Its value as a number; null when the record lacks it.</param>
    /// <param name="names">The enum's names by value, as xEdit gives them.</param>
    public static CsField Enum(string name, string? signature, Func<T, int?> read, IReadOnlyList<string> names) =>
        Text(name, signature, t => read(t) is { } value ? value >= 0 && value < names.Count ? names[value] : value.ToString(CultureInfo.InvariantCulture) : null);

    public static CsField Flags(string name, string? signature, Func<T, ulong?> read, IReadOnlyList<string> names) =>
        new CsFlagsField(name, signature, v => Of(v) is { } t ? read(t) : null, names);

    /// <summary>A link; a nullable one left empty is not there, as xEdit has no subrecord for it.</summary>
    public static CsField Link<TTarget>(string name, string? signature, Func<T, IFormLinkGetter<TTarget>?> read, RecordLink? sets = null)
        where TTarget : class, IMajorRecordGetter =>
        new CsLinkField(name, signature, v => Of(v) is { } t && read(t) is { } link && link is not IFormLinkNullableGetter<TTarget> { FormKeyNullable: null } ? link : null, typeof(TTarget), sets);

    public static CsField Struct(string name, string? signature, Func<T, object?> read, params CsField[] members) =>
        new CsStructField(name, signature, v => Of(v) is { } t ? read(t) : null, members);

    /// <summary>A struct whose members Mutagen keeps on the getter itself.</summary>
    public static CsField Flat(string name, string? signature, params CsField[] members) => Struct(name, signature, t => t, members);

    public static CsField List(string name, string? signature, Func<T, IReadOnlyList<object>?> read, CsField item, CsEditKind? adds = null) =>
        new CsListField(name, signature, v => Of(v) is { } t ? read(t) : null, item, adds);

    private static T? Of(object value) => value as T ?? (value as CsRecord)?.Context.Record as T;
}
