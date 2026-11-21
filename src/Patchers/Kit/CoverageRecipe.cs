// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>Suggests keywords from what of the body an armor's meshes cover, only when the user runs it.</summary>
/// <param name="info">Identity and description.</param>
/// <param name="coverage">The host's coverage.</param>
/// <param name="rules">The keywords and what implies them.</param>
/// <param name="trait">The qualified name of the Trait adding a keyword, by editor ID; null when none is loaded.</param>
public sealed class CoverageRecipe(RecipeInfo info, ICoverage coverage, IReadOnlyList<CoverageRule> rules, Func<string, string?> trait) : IRecipe
{
    public RecipeInfo Info => info;

    public IReadOnlySet<string> Traits { get; } = rules.Select(r => trait(r.Keyword)).OfType<string>().ToHashSet(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, IReadOnlySet<Mutagen.Bethesda.Plugins.Records.MaleFemaleGender>> Measured { get; } =
        rules.Select(r => (Trait: trait(r.Keyword), r.Sex)).Where(r => r.Trait is not null).GroupBy(r => r.Trait!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (IReadOnlySet<Mutagen.Bethesda.Plugins.Records.MaleFemaleGender>)g.Select(r => r.Sex).ToHashSet(), StringComparer.Ordinal);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
    {
        if (!ask.Running)
        {
            yield break;
        }
        var suggested = new HashSet<(string, Mutagen.Bethesda.Plugins.Records.MaleFemaleGender)>();
        foreach (var outcome in Outcomes(record, ask.Sex))
        {
            var rule = outcome.Rule;
            if (!outcome.Holds || trait(rule.Keyword) is not { } name || ask.Dismissed.Contains(name) || !suggested.Add((name, rule.Sex)))
            {
                continue;
            }
            var also = outcome.Reported.Select(t => t.Term.Measure.Describe(t.Value)).ToList();
            var reasons = outcome.Terms.Select(t => t.Term.Measure.Describe(t.Value)).Prepend(rule.Requires?.Description).OfType<string>();
            var reason = Punctuation.List(reasons);
            yield return new Suggestion(name, also.Count > 0 ? Strings.FormatReasonAlso(reason, Punctuation.List(also)) : reason, rule.Sex);
        }
    }

    /// <summary>Every rule weighed for a record, wearer by wearer: none for a record that is not an armor, or a wearer it has no mesh for.</summary>
    /// <param name="record">The record.</param>
    /// <param name="sex">Whose meshes only; null for both.</param>
    /// <remarks>A measure several rules share is worked out once.</remarks>
    public IEnumerable<RuleOutcome> Outcomes(IRecordContext record, Mutagen.Bethesda.Plugins.Records.MaleFemaleGender? sex = null)
    {
        if (record.RecordType != "Armor")
        {
            yield break;
        }
        foreach (var sexRules in rules.Where(r => sex is null || r.Sex == sex).GroupBy(r => r.Sex))
        {
            var gated = sexRules.Where(r => r.Requires?.Holds(record) == false).ToHashSet();
            // measures are records, so the same measure in different rules is one
            List<CoverageMeasure> measures = [.. sexRules.Where(r => !gated.Contains(r)).SelectMany(r => r.Terms.Concat(r.Reported ?? [])).Select(t => t.Measure).Distinct()];
            var checks = measures.SelectMany(m => m.Checks).Distinct().ToList();
            var wearer = sexRules.Key;
            if (coverage.Measure(record, wearer, checks, measures, results =>
            {
                var byCheck = checks.Zip(results).ToDictionary(p => p.First, p => p.Second);
                var heel = new Lazy<float?>(() => coverage.HeelHeight(record, wearer));
                var readings = new CoverageReadings(check => byCheck[check], () => heel.Value);
                return [.. measures.Select(m => m.Value(readings))];
            }) is not { } measured)
            {
                continue;
            }
            var values = measures.Zip(measured).ToDictionary(p => p.First, p => p.Second);
            List<RuleOutcome> outcomes =
            [
                .. sexRules.Select(rule => gated.Contains(rule)
                    ? new RuleOutcome(rule, true, [], [])
                    : new RuleOutcome(rule, false, [.. rule.Terms.Select(t => (t, values[t.Measure]))], [.. (rule.Reported ?? []).Select(t => (t, values[t.Measure]))])),
            ];
            var held = outcomes.Where(o => o.Holds).Select(o => o.Rule.Keyword).ToHashSet(StringComparer.Ordinal);
            foreach (var outcome in outcomes)
            {
                yield return outcome.Rule.Outranked?.FirstOrDefault(held.Contains) is { } by ? outcome with { OutrankedBy = by } : outcome;
            }
        }
    }
}

/// <summary>One rule weighed for a record.</summary>
/// <param name="Rule">The rule.</param>
/// <param name="Gated">Whether the record is not what the rule requires, so its terms were not measured.</param>
/// <param name="Terms">Each term with its measured value.</param>
/// <param name="Reported">Each reported term with its measured value.</param>
public sealed record RuleOutcome(CoverageRule Rule, bool Gated, IReadOnlyList<(CoverageTerm Term, double? Value)> Terms, IReadOnlyList<(CoverageTerm Term, double? Value)> Reported)
{
    /// <summary>The keyword holding for the same wearer that leaves this one unsaid; null when none does.</summary>
    public string? OutrankedBy { get; init; }

    /// <summary>Whether the rule holds: not gated, not outranked, and every term within its bounds.</summary>
    public bool Holds => !Gated && OutrankedBy is null && Terms.All(t => t.Term.Holds(t.Value));
}
