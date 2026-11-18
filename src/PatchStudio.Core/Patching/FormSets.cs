// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Patching;

/// <summary>Filters that only name records, as the project's gestures make them.</summary>
internal static class FormSets
{
    /// <summary>A filter matching exactly the records.</summary>
    public static RuleFilter Filter(IReadOnlyList<FormKey> records) =>
        records.Count == 1 ? new FormIs(records[0]) : new AnyOf([.. records.Select(r => (RuleFilter)new FormIs(r))]);

    /// <summary>The records the filter names, in order; null when it tests more than which record it is.</summary>
    public static IReadOnlyList<FormKey>? Of(RuleFilter filter) => filter switch
    {
        FormIs form => [form.Form],
        AnyOf any when any.Filters.All(f => f is FormIs) => [.. any.Filters.Cast<FormIs>().Select(f => f.Form)],
        _ => null,
    };
}
