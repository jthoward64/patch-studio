// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>What of an installed rule a runtime layer keeps without simulating it.</summary>
public static class RuleProblems
{
    /// <summary>One line per kind: chance rolls and filters left undecided, actions not applied; empty when the rule is fully simulated.</summary>
    public static IEnumerable<UnreadReason> Of(Rule rule)
    {
        if (Leaves(rule.Filter).OfType<Chance>().Any(c => c.Percent < 100))
        {
            yield return UnreadReason.Random(Strings.RuleChance);
        }
        var filters = Leaves(rule.Filter).OfType<FrameworkFilter>().Select(f => f.Key).Distinct(StringComparer.Ordinal).ToList();
        if (filters.Count > 0)
        {
            yield return UnreadReason.Unsupported(Strings.FormatRuleFilters(Punctuation.List(filters)));
        }
        var actions = rule.Changes.OfType<FrameworkAction>().Select(a => a.Key).Distinct(StringComparer.Ordinal).ToList();
        if (actions.Count > 0)
        {
            yield return UnreadReason.Unsupported(Strings.FormatRuleActions(Punctuation.List(actions)));
        }
    }

    private static IEnumerable<RuleFilter> Leaves(RuleFilter filter) => filter switch
    {
        AllOf all => all.Filters.SelectMany(Leaves),
        AnyOf any => any.Filters.SelectMany(Leaves),
        Negated negated => Leaves(negated.Filter),
        _ => [filter],
    };
}
