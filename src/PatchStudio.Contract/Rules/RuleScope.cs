// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Rules;

/// <summary>Which records a filter can match at most, as far as it names them.</summary>
public static class RuleScope
{
    /// <summary>The only forms the filter can match; null when it names none it is limited to.</summary>
    public static IReadOnlySet<FormKey>? Forms(RuleFilter filter) => Limit<FormKey>(filter, f => f is FormIs form ? [form.Form] : null);

    /// <summary>The only record types the filter can match, as <see cref="IRecordContext.RecordType"/> names them; null when it names none it is limited to.</summary>
    public static IReadOnlySet<string>? RecordTypes(RuleFilter filter) => Limit<string>(filter, f => f is RecordTypeIs type ? [type.RecordType] : null);

    // a leaf limits by what it names; all of several by what every limited one shares; any of several only when each is limited
    private static HashSet<T>? Limit<T>(RuleFilter filter, Func<RuleFilter, HashSet<T>?> leaf) => filter switch
    {
        AllOf all => all.Filters.Select(f => Limit(f, leaf)).OfType<HashSet<T>>().Aggregate((HashSet<T>?)null, (shared, next) =>
        {
            if (shared is null)
            {
                return next;
            }
            shared.IntersectWith(next);
            return shared;
        }),
        AnyOf any => any.Filters.Select(f => Limit(f, leaf)).ToList() is var limits && limits.All(l => l is not null)
            ? limits.Aggregate(new HashSet<T>(), (union, next) =>
            {
                union.UnionWith(next!);
                return union;
            })
            : null,
        _ => leaf(filter),
    };
}
