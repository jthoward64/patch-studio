// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>Suggests keywords from what of the body an armor's meshes cover.</summary>
/// <param name="info">Identity and description.</param>
/// <param name="coverage">The host's coverage.</param>
/// <param name="rules">The keywords and what implies them.</param>
/// <param name="trait">The qualified name of the Trait adding a keyword, by editor ID; null when none is loaded.</param>
public sealed class CoverageRecipe(RecipeInfo info, ICoverage coverage, IReadOnlyList<CoverageRule> rules, Func<string, string?> trait) : IRecipe
{
    private static readonly IReadOnlySet<string> NoneDismissed = new HashSet<string>();

    public RecipeInfo Info => info;

    public IEnumerable<string> TraitsFor(IRecordContext record) => Suggest(record, NoneDismissed).Select(s => s.Trait);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, IReadOnlySet<string> dismissed)
    {
        if (record.RecordType != "Armor")
        {
            yield break;
        }
        foreach (var sexRules in rules.GroupBy(r => r.Sex))
        {
            var checks = sexRules.SelectMany(r => r.Terms.Concat(r.Reported ?? [])).SelectMany(t => t.Measure.Checks).Distinct().ToList();
            if (coverage.Check(record, sexRules.Key, checks) is not { } results)
            {
                continue;
            }
            var byCheck = checks.Zip(results).ToDictionary(p => p.First, p => p.Second);
            var heel = new Lazy<float?>(() => coverage.HeelHeight(record, sexRules.Key));
            var readings = new CoverageReadings(check => byCheck[check], () => heel.Value);
            var suggested = new HashSet<string>();
            foreach (var rule in sexRules)
            {
                if (trait(rule.Keyword) is not { } name || suggested.Contains(name) || dismissed.Contains(name) || record.HasKeyword(rule.Keyword)
                    || rule.Requires?.Holds(record) == false)
                {
                    continue;
                }
                var values = rule.Terms.Select(t => (Term: t, Value: t.Measure.Value(readings))).ToList();
                if (values.All(v => v.Term.Holds(v.Value)))
                {
                    suggested.Add(name);
                    var also = (rule.Reported ?? []).Select(t => t.Measure.Describe(t.Measure.Value(readings))).ToList();
                    var reasons = values.Select(v => v.Term.Measure.Describe(v.Value)).Prepend(rule.Requires?.Description).OfType<string>();
                    yield return new Suggestion(name, string.Join(", ", reasons) + (also.Count > 0 ? $" (also: {string.Join(", ", also)})" : ""), sexRules.Key);
                }
            }
        }
    }
}
