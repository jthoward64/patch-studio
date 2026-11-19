// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// A filter over one record type a rule line can say: keywords every one of, any of and none of, then one of some biped slots, one of some plugins, and number
/// ranges.
/// </summary>
/// <param name="All">Keywords the record carries every one of.</param>
/// <param name="Any">Keywords it carries at least one of; empty for no such test.</param>
/// <param name="None">Keywords it carries none of.</param>
/// <param name="Slots">Biped slots it takes one of; empty for no such test.</param>
/// <param name="Plugins">File names of plugins one of which defines it; empty for no such test.</param>
/// <param name="Ranges">Bounds on number fields, at most one per field.</param>
public sealed record LineFilter(
    IReadOnlyList<FormKey> All, IReadOnlyList<FormKey> Any, IReadOnlyList<FormKey> None, IReadOnlyList<int> Slots, IReadOnlyList<string> Plugins, IReadOnlyList<InRange> Ranges)
{
    /// <returns>Null when the filter tests anything else, or more than one group of any one kind.</returns>
    public static LineFilter? Of(RuleFilter filter, string recordType)
    {
        var parts = filter is AllOf all ? all.Filters : [filter];
        if (!parts.Contains(new RecordTypeIs(recordType)))
        {
            return null;
        }
        List<FormKey> every = [], any = [], none = [];
        List<int> slots = [];
        List<string> plugins = [];
        List<InRange> ranges = [];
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
                case AnyOf group when slots.Count == 0 && group.Filters is [_, ..] && group.Filters.All(f => f is HasBipedSlot):
                    slots.AddRange(group.Filters.Cast<HasBipedSlot>().Select(f => f.Slot));
                    break;
                case AnyOf group when plugins.Count == 0 && group.Filters is [_, ..] && group.Filters.All(f => f is DefinedIn):
                    plugins.AddRange(group.Filters.Cast<DefinedIn>().Select(f => f.Plugin));
                    break;
                case InRange range when ranges.All(r => r.Field != range.Field):
                    ranges.Add(range);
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
        return new LineFilter(every, any, none, slots, plugins, ranges);
    }

    /// <summary>Whether it tests only keywords.</summary>
    public bool KeywordsOnly => Slots.Count == 0 && Plugins.Count == 0 && Ranges.Count == 0;

    // null unless every filter carries a keyword by form
    private static List<FormKey>? Keywords(IReadOnlyList<RuleFilter> filters) =>
        filters.All(f => f is HasKeyword { Keyword: KeywordForm }) ? [.. filters.Cast<HasKeyword>().Select(h => ((KeywordForm)h.Keyword).FormKey)] : null;
}
