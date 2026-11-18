// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Derives a project's Edits from its actions with the patchers installed now.</summary>
public static class ProjectReplay
{
    /// <param name="actions">The project's actions, oldest first, with no gestures.</param>
    /// <param name="sessions">The installed patchers, opened for the modlist.</param>
    /// <param name="records">Looks up a record as the load order leaves it; null when it no longer exists.</param>
    /// <param name="modlist">Resolves the keywords the project's rules name; null when no rule filters on more than forms and record types.</param>
    /// <param name="ofType">The records of a type, for a rule limited to types rather than forms; null when no rule needs it.</param>
    /// <param name="only">The records to replay; null for every record the actions reach.</param>
    public static ReplayResult Replay(
        IEnumerable<ProjectAction> actions, PatcherSessions sessions, Func<FormKey, IRecordContext?> records, IModlistContext? modlist = null,
        Func<string, IEnumerable<IRecordContext>>? ofType = null, IReadOnlySet<FormKey>? only = null)
    {
        var problems = new List<string>();
        var flags = new Dictionary<FormKey, FlagKind>();
        var steps = new List<(Rule Rule, SessionRecipe? Recipe)>();
        foreach (var (rule, recipe) in Steps(actions, flags))
        {
            if (recipe is null)
            {
                steps.Add((rule, null));
            }
            else if (sessions.FindRecipe(recipe) is { } found)
            {
                steps.Add((rule, found));
            }
            else
            {
                problems.Add($"Recipe {recipe} is not installed");
            }
        }

        var compiled = steps.Select(s => new ReplayStep(s.Rule, FormSets.Of(s.Rule.Filter) is not null ? null : s.Rule.Filter.Compile(modlist!), s.Recipe)).ToList();
        var candidates = new Dictionary<FormKey, (IRecordContext Record, List<int> Steps)>();
        for (var position = 0; position < compiled.Count; position++)
        {
            foreach (var record in Candidates(compiled[position].Rule, records, ofType, problems))
            {
                if (only is not null && !only.Contains(record.FormKey))
                {
                    continue;
                }
                if (!candidates.TryGetValue(record.FormKey, out var entry))
                {
                    candidates[record.FormKey] = entry = (record, []);
                }
                entry.Steps.Add(position);
            }
        }

        var edits = new List<AppliedEdit>();
        var traits = new Dictionary<FormKey, IReadOnlyDictionary<string, string?>>();
        var dismissed = new Dictionary<FormKey, IReadOnlySet<string>>();
        var matched = new Dictionary<Rule, List<FormKey>>();
        foreach (var (key, (record, indices)) in candidates)
        {
            var result = new RecordReplay(record, sessions, modlist!, problems).Run(compiled, indices);
            edits.AddRange(result.Edits);
            if (result.Traits.Count > 0)
            {
                traits[key] = result.Traits;
            }
            foreach (var position in result.Filtered)
            {
                if (!matched.TryGetValue(compiled[position].Rule, out var those))
                {
                    matched[compiled[position].Rule] = those = [];
                }
                those.Add(key);
            }
            if (result.Suppressed.Count > 0)
            {
                dismissed[key] = result.Suppressed;
            }
        }
        return new ReplayResult(edits, traits, [.. problems.Distinct(StringComparer.Ordinal)], dismissed, flags)
        {
            Matched = matched.ToDictionary(m => m.Key, m => (IReadOnlyList<FormKey>)m.Value),
        };
    }

    /// <summary>The project's own rules in order, as its actions leave them; Recipes applied to records are left out.</summary>
    /// <param name="actions">The project's actions, oldest first, with no gestures.</param>
    public static IReadOnlyList<Rule> Rules(IEnumerable<ProjectAction> actions) => [.. Steps(actions, []).Where(s => s.Recipe is null).Select(s => s.Rule)];

    // the ordered steps the actions leave, each a rule or a Recipe over records, and each record's last flag
    private static List<(Rule Rule, string? Recipe)> Steps(IEnumerable<ProjectAction> actions, Dictionary<FormKey, FlagKind> flags)
    {
        var steps = new List<(Rule Rule, string? Recipe)>();
        foreach (var action in actions)
        {
            switch (action)
            {
                case ApplyRecipe recipe:
                    steps.Add((new Rule(FormSets.Filter(recipe.Records), []), recipe.Recipe));
                    break;
                case AddRule add:
                    steps.Add((add.Rule, null));
                    break;
                case RemoveRule remove:
                    if (Find(steps, remove.Rule) is var removed and >= 0)
                    {
                        steps.RemoveAt(removed);
                    }
                    break;
                case ReplaceRule replace:
                    if (Find(steps, replace.Old) is var replaced and >= 0)
                    {
                        steps.RemoveAt(replaced);
                        steps.InsertRange(replaced, replace.New.Select(r => (r, (string?)null)));
                    }
                    break;
                case CreateRecord or IgnoreRuleFiles:
                    break;
                case SetFlag flag:
                    foreach (var record in flag.Records)
                    {
                        if (flag.Flag == FlagKind.None)
                        {
                            flags.Remove(record);
                        }
                        else
                        {
                            flags[record] = flag.Flag;
                        }
                    }
                    break;
                case ApplyTrait or RemoveTrait or DismissSuggestion:
                    throw new ArgumentException($"{action} is a gesture ProjectSession.Do records as rules", nameof(actions));
                default:
                    throw new UnreachableException();
            }
        }
        return steps;
    }

    private static int Find(List<(Rule Rule, string? Recipe)> steps, Rule rule) => steps.FindIndex(s => s.Recipe is null && s.Rule.Equals(rule));

    // the records a rule is limited to, by form, else by record type
    private static IEnumerable<IRecordContext> Candidates(
        Rule rule, Func<FormKey, IRecordContext?> records, Func<string, IEnumerable<IRecordContext>>? ofType, List<string> problems)
    {
        if (RuleScope.Forms(rule.Filter) is { } forms)
        {
            var found = new List<IRecordContext>();
            foreach (var form in forms)
            {
                if (records(form) is { } context)
                {
                    found.Add(context);
                }
                else
                {
                    problems.Add($"Record {form} is no longer in the modlist");
                }
            }
            return found;
        }
        if (RuleScope.RecordTypes(rule.Filter) is { } types && ofType is not null)
        {
            return types.SelectMany(ofType);
        }
        problems.Add("A rule names no records or record types to apply to, so it is left out");
        return [];
    }
}
