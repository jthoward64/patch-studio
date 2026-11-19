// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>Filters a rule line's reading builds from.</summary>
public static class RuleFilters
{
    /// <summary>Holds for every record.</summary>
    public static RuleFilter Everything { get; } = new AllOf([]);

    /// <summary>Holds for no record.</summary>
    public static RuleFilter Nothing { get; } = new AnyOf([]);

    /// <summary>The record is of one of the types.</summary>
    public static RuleFilter Types(IEnumerable<string> types) => new AnyOf([.. types.Select(t => new RecordTypeIs(t))]);

    /// <summary>Every filter given holds.</summary>
    public static RuleFilter All(params RuleFilter?[] filters) => new AllOf([.. filters.OfType<RuleFilter>()]);

    /// <summary>The filter's leaves, through groups, negations and the filters links look through.</summary>
    public static IEnumerable<RuleFilter> Leaves(RuleFilter filter) => filter switch
    {
        AllOf all => all.Filters.SelectMany(Leaves),
        AnyOf any => any.Filters.SelectMany(Leaves),
        Negated negated => Leaves(negated.Filter),
        LinkedRecord linked => [linked, .. Leaves(linked.Filter)],
        _ => [filter],
    };
}
