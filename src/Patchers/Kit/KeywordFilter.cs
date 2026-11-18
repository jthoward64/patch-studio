// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>A filter over one record type by keywords alone: every one of some, any of others, none of the rest.</summary>
/// <param name="All">Keywords the record carries every one of.</param>
/// <param name="Any">Keywords it carries at least one of; empty for no such test.</param>
/// <param name="None">Keywords it carries none of.</param>
public sealed record KeywordFilter(IReadOnlyList<FormKey> All, IReadOnlyList<FormKey> Any, IReadOnlyList<FormKey> None)
{
    /// <returns>Null when the filter tests anything else, or more than one group of keywords any of which will do.</returns>
    public static KeywordFilter? Of(RuleFilter filter, string recordType)
    {
        var parts = filter is AllOf all ? all.Filters : [filter];
        if (!parts.Contains(new RecordTypeIs(recordType)))
        {
            return null;
        }
        List<FormKey> every = [], any = [], none = [];
        foreach (var part in parts.Where(p => p != new RecordTypeIs(recordType)))
        {
            switch (part)
            {
                case HasKeyword { Keyword: KeywordForm form }:
                    every.Add(form.FormKey);
                    break;
                case AnyOf group when any.Count == 0 && Keywords(group.Filters) is { Count: > 0 } keywords:
                    any.AddRange(keywords);
                    break;
                case Negated { Filter: HasKeyword { Keyword: KeywordForm form } }:
                    none.Add(form.FormKey);
                    break;
                case Negated { Filter: AnyOf group } when Keywords(group.Filters) is { } keywords:
                    none.AddRange(keywords);
                    break;
                default:
                    return null;
            }
        }
        return new KeywordFilter(every, any, none);
    }

    // null unless every filter carries a keyword by form
    private static List<FormKey>? Keywords(IReadOnlyList<RuleFilter> filters) =>
        filters.All(f => f is HasKeyword { Keyword: KeywordForm }) ? [.. filters.Cast<HasKeyword>().Select(h => ((KeywordForm)h.Keyword).FormKey)] : null;
}
