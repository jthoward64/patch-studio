// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>Suggests keywords from what of the body an armor's meshes cover, only when the user runs it.</summary>
/// <param name="info">Identity and description.</param>
/// <param name="meshShape">The host's mesh shape.</param>
/// <param name="written">The keywords and what implies them, as written.</param>
/// <param name="trait">The qualified name of the Trait adding a keyword, by editor ID; null when none is loaded.</param>
/// <param name="learned">The keywords a model decides in place of their rules; null to go by the rules alone.</param>
/// <param name="modlist">Where a model reads which game it is; null not to.</param>
public sealed class MeshShapeRecipe(RecipeInfo info, IMeshShape meshShape, IReadOnlyList<MeshShapeRule> written, Func<string, string?> trait, LearnedKeywords? learned = null, IModlistContext? modlist = null) : IRecipe
{
    private readonly IReadOnlyList<MeshShapeRule> _rules = learned?.Over(written) ?? written;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(Mutagen.Bethesda.Plugins.Records.MaleFemaleGender, bool, string), (IReadOnlyList<MeshShapeMeasure>, IReadOnlyList<MeshShapeCheck>, bool)> _asked = new();

    private readonly System.Collections.Concurrent.ConcurrentDictionary<LearnedReading, LearnedReading> _readings = new();

    public RecipeInfo Info => info;

    public RecipeType Type => RecipeTypes.MeshShape;

    public IReadOnlySet<string> RecordTypes => ItemTypes.Armor;

    public IReadOnlySet<string> Traits { get; } = written.Select(r => trait(r.Keyword)).OfType<string>().ToHashSet(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, IReadOnlySet<Mutagen.Bethesda.Plugins.Records.MaleFemaleGender>> Measured { get; } =
        written.Select(r => (Trait: trait(r.Keyword), r.Sex)).Where(r => r.Trait is not null).GroupBy(r => r.Trait!, StringComparer.Ordinal)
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

    /// <summary>The group of keywords a keyword is suggested one of, the likeliest holding; null when it is suggested on its own.</summary>
    /// <param name="keyword">The keyword's editor ID.</param>
    public string? Group(string keyword) => learned?.Group?.Invoke(keyword);

    /// <summary>This Recipe going by its rules alone, without the model.</summary>
    public MeshShapeRecipe Rules() => new(info, meshShape, written, trait, modlist: modlist);

    /// <summary>Every rule weighed for a record, wearer by wearer: none for a record that is not an armor, or a wearer it has no mesh for.</summary>
    /// <param name="record">The record.</param>
    /// <param name="sex">Whose meshes only; null for both.</param>
    /// <remarks>A measure several rules share is worked out once.</remarks>
    public IEnumerable<RuleOutcome> Outcomes(IRecordContext record, Mutagen.Bethesda.Plugins.Records.MaleFemaleGender? sex = null) =>
        record.RecordType != "Armor" ? [] : _rules.Where(r => sex is null || r.Sex == sex).GroupBy(r => r.Sex).SelectMany(g => Weigh(record, g, false)?.Outcomes ?? []);

    /// <summary>What a model reads of an armor on a wearer, as <see cref="MeshShapeFeatures.Of"/> gives it; null for a record that is not an armor, or a wearer it has no mesh for.</summary>
    /// <param name="record">The armor.</param>
    /// <param name="sex">The wearer's sex.</param>
    public IReadOnlyDictionary<string, double>? Features(IRecordContext record, Mutagen.Bethesda.Plugins.Records.MaleFemaleGender sex) =>
        record.RecordType != "Armor" ? null : _rules.Where(r => r.Sex == sex).GroupBy(r => r.Sex).Select(g => Weigh(record, g, true)?.Features).FirstOrDefault();

    private (List<RuleOutcome> Outcomes, Dictionary<string, double>? Features)? Weigh(IRecordContext record, IGrouping<Mutagen.Bethesda.Plugins.Records.MaleFemaleGender, MeshShapeRule> sexRules, bool features)
    {
        var gated = sexRules.Where(r => r.Requires?.Holds(record) == false).ToHashSet();
        var wearer = sexRules.Key;
        var (asked, checks, learns) = Asked(wearer, sexRules, gated, features);
        var about = learns ? string.Join(",", MeshShapeFeatures.About(record, modlist).Keys.Order(StringComparer.Ordinal)) : "";
        // a likelihood is asked for by what it depends on, and the cloth readings behind it only when they are wanted themselves
        List<object> passed =
        [
            .. asked.Select(m => m is LearnedLikelihood l ? Reading(new LearnedReading(l.Head, learned!.Model.Id, wearer, about)) : (object)m),
            .. features ? MeshShapeFeatures.Raw.Select(r => r.Measure) : [],
        ];
        if (meshShape.Measure(record, wearer, checks, passed, results =>
        {
            var byCheck = checks.Zip(results).ToDictionary(p => p.First, p => p.Second);
            var heel = new Lazy<float?>(() => meshShape.HeelHeight(record, wearer));
            var readings = new MeshShapeReadings(check => byCheck[check], () => heel.Value);
            IReadOnlyDictionary<string, double>? rated = null;
            return
            [
                .. passed.Select(m => m is LearnedReading l
                    ? (rated ??= learned!.Model.Likelihoods(MeshShapeFeatures.Of(record, raw => raw.Value(readings), modlist), wearer))[l.Head]
                    : ((MeshShapeMeasure)m).Value(readings)),
            ];
        }) is not { } measured)
        {
            return null;
        }
        var values = asked.Zip(measured).ToDictionary(p => p.First, p => p.Second);
        Dictionary<string, double>? read = null;
        if (features)
        {
            var raw = MeshShapeFeatures.Raw.Select(r => r.Measure).Zip(measured.Skip(asked.Count)).ToDictionary(p => p.First, p => p.Second);
            read = MeshShapeFeatures.Of(record, m => raw.GetValueOrDefault(m), modlist);
        }
        List<RuleOutcome> outcomes =
        [
            .. sexRules.Select(rule => gated.Contains(rule)
                ? new RuleOutcome(rule, true, [], [])
                : new RuleOutcome(rule, false, [.. rule.Terms.Select(t => (t, values[t.Measure]))], [.. (rule.Reported ?? []).Select(t => (t, values[t.Measure]))])),
        ];
        return (OnePerGroup(Outranked(outcomes)), read);
    }

    // one instance for equal readings, so the host names each once
    private LearnedReading Reading(LearnedReading reading) => _readings.GetOrAdd(reading, reading);

    // the measures the rules not gated ask for, and the checks behind them and, when wanted, the cloth readings'; once per wearer and set of rules gated
    private (IReadOnlyList<MeshShapeMeasure> Asked, IReadOnlyList<MeshShapeCheck> Checks, bool Learns) Asked(
        Mutagen.Bethesda.Plugins.Records.MaleFemaleGender wearer, IEnumerable<MeshShapeRule> rules, HashSet<MeshShapeRule> gated, bool features)
    {
        var key = (wearer, features, string.Join(',', _rules.Select((r, i) => gated.Contains(r) ? i : -1).Where(i => i >= 0)));
        if (_asked.TryGetValue(key, out var known))
        {
            return known;
        }
        // measures are records, so the same measure in different rules is one
        List<MeshShapeMeasure> asked = [.. rules.Where(r => !gated.Contains(r)).SelectMany(r => r.Terms.Concat(r.Reported ?? [])).Select(t => t.Measure).Distinct()];
        var learns = asked.OfType<LearnedLikelihood>().Any();
        List<MeshShapeCheck> checks = [.. asked.Concat(learns || features ? MeshShapeFeatures.Raw.Select(r => r.Measure) : []).SelectMany(m => m.Checks).Distinct()];
        return _asked.GetOrAdd(key, (asked, checks, learns));
    }

    // of the keywords holding for a wearer in one group, only the likeliest holds; one the model does not decide gives way
    // to one it does
    private List<RuleOutcome> OnePerGroup(List<RuleOutcome> outcomes)
    {
        var likeliest = outcomes.Where(o => o.Holds && Group(o.Rule.Keyword) is not null).GroupBy(o => Group(o.Rule.Keyword)!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.MaxBy(Likelihood)!.Rule.Keyword, StringComparer.Ordinal);
        return [.. outcomes.Select(o => o.Holds && Group(o.Rule.Keyword) is { } g && likeliest[g] != o.Rule.Keyword ? o with { OutrankedBy = likeliest[g] } : o)];
    }

    private static double Likelihood(RuleOutcome outcome) =>
        outcome.Terms.FirstOrDefault(t => t.Term.Measure is LearnedLikelihood) is { Value: { } likelihood } ? likelihood : 0;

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
public sealed record RuleOutcome(MeshShapeRule Rule, bool Gated, IReadOnlyList<(MeshShapeTerm Term, double? Value)> Terms, IReadOnlyList<(MeshShapeTerm Term, double? Value)> Reported)
{
    /// <summary>The keyword holding for the same wearer that leaves this one unsaid; null when none does.</summary>
    public string? OutrankedBy { get; init; }

    /// <summary>Whether the rule holds: not gated, not outranked, and every term within its bounds.</summary>
    public bool Holds => !Gated && OutrankedBy is null && Terms.All(t => t.Term.Holds(t.Value));
}
