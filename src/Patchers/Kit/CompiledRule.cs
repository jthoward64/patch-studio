// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>An installed rule with its filter compiled against the modlist, for a layer to try on every record.</summary>
/// <param name="Rule">The rule.</param>
/// <param name="Matches">Its filter without the chance, compiled.</param>
/// <param name="Percent">The chance it applies to a record its filter matches.</param>
public sealed record CompiledRule(Rule Rule, RecordMatch Matches, double Percent = 100)
{
    public static CompiledRule Of(Rule rule, IModlistContext modlist)
    {
        var (filter, percent) = Split(rule);
        return new(rule, filter.Compile(modlist), percent);
    }

    /// <summary>Whether the rule can apply to any record, by a roll or without one.</summary>
    public static bool CanApply(Rule rule) => Split(rule).Filter.CanMatch;

    private static (RuleFilter Filter, double Percent) Split(Rule rule) =>
        rule.Filter is AllOf all && all.Filters.OfType<Chance>().Where(Rolled).ToList() is [var chance]
            ? (new AllOf([.. all.Filters.Where(f => !ReferenceEquals(f, chance))]), chance.Percent)
            : (rule.Filter, 100);

    private static bool Rolled(Chance chance) => chance.Percent is > 0 and < 100;
}
