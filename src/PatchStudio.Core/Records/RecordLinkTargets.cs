// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Records;

/// <summary>The forms a record links to, as Mutagen reads its links.</summary>
public static class RecordLinkTargets
{
    /// <summary>Each form the record links to with the record type the link takes, once each; none when its links cannot be read.</summary>
    public static IReadOnlySet<(FormKey Form, Type Type)> Links(IMajorRecordGetter record) =>
        Untrusted.Try(() => record.EnumerateFormLinks(false).Where(l => !l.FormKey.IsNull).Select(l => (l.FormKey, l.Type)).ToHashSet()) ?? [];

    /// <summary>The forms the record links to; none when its links cannot be read.</summary>
    public static IReadOnlySet<FormKey> Of(IMajorRecordGetter record) => Links(record).Select(l => l.Form).ToHashSet();

    /// <summary>The record types the record's links to a form take; none when its links cannot be read.</summary>
    public static IReadOnlySet<Type> Types(IMajorRecordGetter record, FormKey form) => Links(record).Where(l => l.Form == form).Select(l => l.Type).ToHashSet();

    /// <summary>Whether a record type can stand in every link taking these types.</summary>
    public static bool Fits(Type getter, IEnumerable<Type> types) => types.All(t => t.IsAssignableFrom(getter));

    /// <summary>Whether each link the record holds to a form can hold another record in its place; false when its links cannot be read.</summary>
    public static bool CanHold(IMajorRecordGetter record, FormKey from, IMajorRecordGetter to) =>
        Untrusted.Holds((r, t) => Fits(t.GetType(), r.EnumerateFormLinks(false).Where(l => l.FormKey == from).Select(l => l.Type)), record, to);
}
