// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>
/// Elements read from a getter of type <typeparamref name="T"/>, which a record's top level reads from the record's own getter, or as the
/// project's Edits leave the record where an Edit can change the element.
/// </summary>
internal static class CsFields<T>
    where T : class
{
    public static CsField Text(string name, string? signature, Func<T, string?> read) => new CsTextField(name, signature, v => Of(v) is { } t ? read(t) : null);

    /// <summary>A whole number; <c>edited</c> is the field an Edit sets it through, null for one no Edit sets.</summary>
    public static CsField Number(string name, string? signature, Func<T, long?> read, RecordField? edited = null) =>
        new CsTextField(name, signature, v => (Edited(v, edited) is { } e ? (long)Math.Round(e) : Of(v) is { } t ? read(t) : null)?.ToString(CultureInfo.InvariantCulture));

    /// <summary>
    /// A single precision float, with the six decimals xEdit's edit value gives it; <c>edited</c> is the field an Edit sets it through, null
    /// for one no Edit sets.
    /// </summary>
    public static CsField Float(string name, string? signature, Func<T, float?> read, RecordField? edited = null) =>
        new CsTextField(name, signature, v => (Edited(v, edited) is { } e ? (float)e : Of(v) is { } t ? read(t) : null)?.ToString("F6", CultureInfo.InvariantCulture));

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
        new CsLinkField(
            name, signature,
            v => sets is { } set && v is CsRecord record
                ? record.Context.Link(set) is { } form ? new FormLink<TTarget>(form) : null
                : Of(v) is { } t && read(t) is { } link && link is not IFormLinkNullableGetter<TTarget> { FormKeyNullable: null } ? link : null,
            typeof(TTarget), sets);

    public static CsField Struct(string name, string? signature, Func<T, object?> read, params CsField[] members) =>
        new CsStructField(name, signature, v => Of(v) is { } t ? read(t) : null, members);

    /// <summary>A struct whose members Mutagen keeps on the getter itself; its value is its container's, so members read as a record's top level does.</summary>
    public static CsField Flat(string name, string? signature, params CsField[] members) => new CsStructField(name, signature, v => Of(v) is null ? null : v, members);

    public static CsField List(string name, string? signature, Func<T, IReadOnlyList<object>?> read, CsField item, CsEditKind? adds = null) =>
        new CsListField(name, signature, v => Of(v) is { } t ? read(t) : null, item, adds);

    /// <summary>
    /// A list of keywords, such as a record's own, its attach parent slots or a recipe's categories; <c>edited</c> reads them as Edits leave the
    /// record.
    /// </summary>
    public static CsField Keywords(
        string name, string? signature, Func<T, IReadOnlyList<IFormLinkGetter<IKeywordGetter>>?> read, CsField item, CsEditKind? adds, Func<IRecordContext, IReadOnlySet<FormKey>?> edited) =>
        new CsListField(
            name, signature,
            v => v is CsRecord record && edited(record.Context) is { } forms
                ? Merged(Of(v) is { } t ? read(t) : null, forms)
                : Of(v) is { } own ? read(own) : null,
            item, adds);

    // the record's own order for those it keeps, then those Edits added
    private static List<object> Merged(IReadOnlyList<IFormLinkGetter<IKeywordGetter>>? own, IReadOnlySet<FormKey> forms)
    {
        var kept = (own ?? []).Where(k => forms.Contains(k.FormKey)).ToList();
        var known = kept.Select(k => k.FormKey).ToHashSet();
        return [.. kept, .. forms.Where(f => !known.Contains(f)).Select(f => new FormLink<IKeywordGetter>(f))];
    }

    private static double? Edited(object value, RecordField? field) => field is { } f && value is CsRecord record ? record.Context.Field(f) : null;

    private static T? Of(object value) => value as T ?? (value as CsRecord)?.Context.Record as T;
}
