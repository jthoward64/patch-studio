// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Patching;

/// <summary>Filters that name records, as the project's gestures and imported rules make them.</summary>
internal static class FormSets
{
    /// <summary>A filter matching exactly the records.</summary>
    public static RuleFilter Filter(IReadOnlyList<FormKey> records) =>
        records.Count == 1 ? new FormIs(records[0]) : new AnyOf([.. records.Select(r => (RuleFilter)new FormIs(r))]);

    /// <summary>The records the filter names, in order; null when it tests more than which record it is.</summary>
    public static IReadOnlyList<FormKey>? Of(RuleFilter filter) => filter switch
    {
        FormIs form => [form.Form],
        AnyOf { Filters.Count: > 0 } any when any.Filters.Select(Of).ToList() is var parts && parts.All(p => p is not null) => [.. parts.SelectMany(p => p!)],
        _ => null,
    };

    /// <returns>
    /// The records a filter names and the filter naming others in their place, its other tests kept: the whole filter, or the one part of an
    /// <see cref="AllOf"/> that names records; null when neither does.
    /// </returns>
    public static (IReadOnlyList<FormKey> Forms, Func<IReadOnlyList<FormKey>, RuleFilter> Naming)? Named(RuleFilter filter) =>
        Of(filter) is { } forms ? (forms, Filter)
        : filter is AllOf all && all.Filters.Select((f, i) => (Forms: Of(f), Index: i)).Where(p => p.Forms is not null).ToList() is [var part]
            ? (part.Forms!, others => new AllOf([.. all.Filters.Select((f, i) => i == part.Index ? Filter(others) : f)]))
            : null;
}
