// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Projects;

/// <param name="Target">Where the records are given.</param>
/// <param name="Rules">The project's rules giving them there, one per record.</param>
public sealed record GivenTarget(DistributionTarget Target, IReadOnlyList<Rule> Rules)
{
    /// <summary>The records given there.</summary>
    public IEnumerable<FormKey> Records => Rules.Select(r => Distribution.Of(r)!.Record);
}

/// <summary>The project's rules giving records to targets, one rule per record and target.</summary>
public static class Distributions
{
    /// <summary>Where the project's rules give the records, each target once in the order first given.</summary>
    /// <param name="rules">The project's own rules.</param>
    /// <param name="records">The records.</param>
    public static IReadOnlyList<GivenTarget> Of(IEnumerable<Rule> rules, IReadOnlySet<FormKey> records) =>
    [
        .. rules.Select(r => (Rule: r, Distribution: Distribution.Of(r)))
            .Where(r => r.Distribution is { } d && records.Contains(d.Record))
            .GroupBy(r => r.Distribution!.Target)
            .Select(g => new GivenTarget(g.Key, [.. g.Select(r => r.Rule)])),
    ];

    /// <summary>A group of NPCs given a count of a record.</summary>
    public static DistributionTarget To(NpcGroup group, short count) => new(group, null, Count: count);

    /// <summary>A record given into another: a leveled list takes a level and count, a container a count, an outfit and a form list neither.</summary>
    /// <param name="into">The record given into.</param>
    /// <param name="recordType">Its type.</param>
    /// <param name="level">The level a leveled list offers it at.</param>
    /// <param name="count">How many.</param>
    public static DistributionTarget Into(FormKey into, string recordType, short level, short count) => Distributables.PlaceOf(recordType) switch
    {
        DistributionPlace.LeveledList => new(null, into, level, count),
        DistributionPlace.Worn => new(null, into),
        DistributionPlace.FormList => new(null, into, Listed: true),
        _ => new(null, into, Count: count),
    };

    /// <summary>The target as a rule giving a record of the type keeps it, such as a faction given one at a time.</summary>
    public static DistributionTarget Kept(DistributionTarget target, string recordType) =>
        Distribution.Of(new Distribution(default, target).Rule(recordType))!.Target;

    /// <summary>A rule for each record not given there already.</summary>
    /// <param name="target">Where.</param>
    /// <param name="records">The records.</param>
    /// <param name="recordType">Their type.</param>
    /// <param name="rules">The project's own rules.</param>
    public static IReadOnlyList<ProjectAction> Give(DistributionTarget target, IEnumerable<FormKey> records, string recordType, IEnumerable<Rule> rules)
    {
        var kept = Kept(target, recordType);
        var given = Of(rules, records.ToHashSet()).FirstOrDefault(g => g.Target == kept)?.Records.ToHashSet() ?? [];
        return [.. records.Distinct().Where(r => !given.Contains(r)).Select(r => new AddRule(new Distribution(r, kept).Rule(recordType)))];
    }

    /// <summary>Takes back the rules giving the records there.</summary>
    public static IReadOnlyList<ProjectAction> TakeBack(GivenTarget given) => [.. given.Rules.Select(r => new RemoveRule(r))];
}
