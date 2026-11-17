// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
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
            var checks = sexRules.SelectMany(r => r.Terms.Concat(r.Reported ?? [])).Select(t => t.Check).Distinct().ToList();
            if (coverage.Check(record, sexRules.Key, checks) is not { } results)
            {
                continue;
            }
            var blocked = checks.Zip(results).ToDictionary(p => p.First, p => CoverageTerm.Blocked(p.Second));
            var suggested = new HashSet<string>();
            foreach (var rule in sexRules)
            {
                if (trait(rule.Keyword) is not { } name || suggested.Contains(name) || dismissed.Contains(name) || record.HasKeyword(rule.Keyword)
                    || (rule.Requires is { Count: > 0 } requires && !requires.Any(record.HasKeyword)))
                {
                    continue;
                }
                var shares = rule.Terms.Select(t => (Term: t, Share: blocked[t.Check])).ToList();
                if (shares.All(s => s.Share is { } share && share >= s.Term.AtLeast && share <= s.Term.AtMost))
                {
                    suggested.Add(name);
                    var also = (rule.Reported ?? []).Select(t => Share(t.Name, blocked[t.Check])).ToList();
                    yield return new Suggestion(name, string.Join(", ", shares.Select(s => Share(s.Term.Name, s.Share))) + (also.Count > 0 ? $" (also: {string.Join(", ", also)})" : ""));
                }
            }
        }
    }

    private static string Share(string name, double? share) =>
        $"{name} {(share is { } value ? (value * 100).ToString("F0", CultureInfo.InvariantCulture) + "%" : "unknown")} covered";
}
