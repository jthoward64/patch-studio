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
/// <param name="model">What was learned from tagged outfits, deciding its keywords for women in place of their rules; null to go by the rules alone.</param>
/// <param name="modlist">Where a model reads an armor's keywords and the game; null to read neither.</param>
public sealed class CoverageRecipe(RecipeInfo info, ICoverage coverage, IReadOnlyList<CoverageRule> rules, Func<string, string?> trait, CoverageModel? model = null, IModlistContext? modlist = null) : IRecipe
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

    /// <summary>This Recipe going by its rules alone, without the model.</summary>
    public CoverageRecipe Rules() => new(info, coverage, rules, trait, modlist: modlist);

    /// <summary>Every rule weighed for a record, wearer by wearer: none for a record that is not an armor, or a wearer it has no mesh for.</summary>
    /// <param name="record">The record.</param>
    /// <param name="sex">Whose meshes only; null for both.</param>
    /// <remarks>A measure several rules share is worked out once. A keyword the model decides is one outcome, its likelihood.</remarks>
    public IEnumerable<RuleOutcome> Outcomes(IRecordContext record, Mutagen.Bethesda.Plugins.Records.MaleFemaleGender? sex = null) =>
        record.RecordType != "Armor" ? [] : rules.Where(r => sex is null || r.Sex == sex).GroupBy(r => r.Sex).SelectMany(g => Weigh(record, g, false)?.Outcomes ?? []);

    /// <summary>What a model reads of an armor on a wearer, as <see cref="CoverageFeatures.Of"/> gives it; null for a record that is not an armor, or a wearer it has no mesh for.</summary>
    /// <param name="record">The armor.</param>
    /// <param name="sex">The wearer's sex.</param>
    public IReadOnlyDictionary<string, double>? Features(IRecordContext record, Mutagen.Bethesda.Plugins.Records.MaleFemaleGender sex) =>
        record.RecordType != "Armor" ? null : rules.Where(r => r.Sex == sex).GroupBy(r => r.Sex).Select(g => Weigh(record, g, true)?.Features).FirstOrDefault();

    private (List<RuleOutcome> Outcomes, Dictionary<string, double>? Features)? Weigh(IRecordContext record, IGrouping<Mutagen.Bethesda.Plugins.Records.MaleFemaleGender, CoverageRule> sexRules, bool features)
    {
        var gated = sexRules.Where(r => r.Requires?.Holds(record) == false).ToHashSet();
        List<string> learned = model is null || sexRules.Key != Mutagen.Bethesda.Plugins.Records.MaleFemaleGender.Female ? [] : [.. model.Keywords.Where(k => sexRules.Any(r => r.Keyword == k))];
        var reads = features || learned.Count > 0;
        // measures are records, so the same measure in different rules is one
        List<CoverageMeasure> measures =
        [
            .. sexRules.Where(r => !gated.Contains(r)).SelectMany(r => r.Terms.Concat(r.Reported ?? [])).Select(t => t.Measure)
                .Concat(reads ? CoverageFeatures.Raw.Select(r => r.Measure) : []).Distinct(),
        ];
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
            return null;
        }
        var values = measures.Zip(measured).ToDictionary(p => p.First, p => p.Second);
        List<RuleOutcome> outcomes =
        [
            .. sexRules.Select(rule => gated.Contains(rule)
                ? new RuleOutcome(rule, true, [], [])
                : new RuleOutcome(rule, false, [.. rule.Terms.Select(t => (t, values[t.Measure]))], [.. (rule.Reported ?? []).Select(t => (t, values[t.Measure]))])),
        ];
        var read = reads ? CoverageFeatures.Of(record, m => values.GetValueOrDefault(m), modlist) : null;
        var likelihoods = learned.Count > 0 ? model!.Likelihoods(read!, wearer) : null;
        foreach (var keyword in learned)
        {
            List<CoverageRule> own = [.. sexRules.Where(r => r.Keyword == keyword)];
            var rule = new CoverageRule(keyword, wearer, [new CoverageTerm(new LearnedLikelihood(), AtLeast: model!.Threshold(keyword, wearer))], own[0].Requires,
                Outranked: own.SelectMany(r => r.Outranked ?? []).Distinct().ToList() is { Count: > 0 } over ? over : null);
            var isGated = own.All(gated.Contains);
            outcomes.RemoveAll(o => o.Rule.Keyword == keyword);
            outcomes.Add(new RuleOutcome(rule, isGated, isGated ? [] : [(rule.Terms[0], likelihoods![keyword])], []));
        }
        return (Outranked(outcomes), read);
    }

    // each outcome marked with the first keyword holding for the same wearer that outranks it
    private static List<RuleOutcome> Outranked(List<RuleOutcome> outcomes)
    {
        var held = outcomes.Where(o => o.Holds).Select(o => o.Rule.Keyword).ToHashSet(StringComparer.Ordinal);
        return [.. outcomes.Select(o => o.Rule.Outranked?.FirstOrDefault(held.Contains) is { } by ? o with { OutrankedBy = by } : o)];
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
