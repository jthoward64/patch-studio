// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Derives a project's Edits from its actions with the patchers installed now.</summary>
public static class ProjectReplay
{
    /// <param name="actions">The project's actions, oldest first.</param>
    /// <param name="sessions">The installed patchers, opened for the modlist.</param>
    /// <param name="records">Looks up a record as the load order leaves it; null when it no longer exists.</param>
    /// <param name="modlist">Resolves the keywords the project's rules name; null when no rule filters on more than forms and record types.</param>
    /// <param name="ofType">The records of a type, for a rule limited to types rather than forms; null when no rule needs it.</param>
    public static ReplayResult Replay(
        IEnumerable<ProjectAction> actions, PatcherSessions sessions, Func<FormKey, IRecordContext?> records, IModlistContext? modlist = null,
        Func<string, IEnumerable<IRecordContext>>? ofType = null)
    {
        var steps = new List<(Rule Rule, SessionRecipe? Recipe)>();
        var problems = new List<string>();
        var flags = new Dictionary<FormKey, FlagKind>();
        foreach (var action in actions)
        {
            switch (action)
            {
                case ApplyTrait apply:
                    steps.Add((new Rule(Forms(apply.Records), [new HasTrait(apply.Trait, apply.Recipe)]), null));
                    break;
                case RemoveTrait remove:
                    steps.Add((new Rule(Forms(remove.Records), [new NotTrait(remove.Trait)]), null));
                    break;
                case ApplyRecipe recipe:
                    if (sessions.FindRecipe(recipe.Recipe) is { } found)
                    {
                        steps.Add((new Rule(Forms(recipe.Records), []), found));
                    }
                    else
                    {
                        problems.Add($"Recipe {recipe.Recipe} is not installed");
                    }
                    break;
                case AddRule add:
                    steps.Add((add.Rule, null));
                    break;
                case RemoveRule remove:
                    var at = steps.FindIndex(s => s.Recipe is null && s.Rule.Equals(remove.Rule));
                    if (at >= 0)
                    {
                        steps.RemoveAt(at);
                    }
                    break;
                case CreateRecord:
                    break;
                case DismissSuggestion dismiss:
                    steps.Add((new Rule(Forms(dismiss.Records), [new SuppressSuggestion(dismiss.Trait)]), null));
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
                default:
                    throw new UnreachableException();
            }
        }

        var compiled = steps.Select(s => new ReplayStep(s.Rule, NamesFormsOnly(s.Rule.Filter) ? null : s.Rule.Filter.Compile(modlist!), s.Recipe)).ToList();
        var candidates = new Dictionary<FormKey, (IRecordContext Record, List<int> Steps)>();
        for (var position = 0; position < compiled.Count; position++)
        {
            foreach (var record in Candidates(compiled[position].Rule, records, ofType, problems))
            {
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
        foreach (var (key, (record, indices)) in candidates)
        {
            var result = new RecordReplay(record, sessions, modlist!, problems).Run(compiled, indices);
            edits.AddRange(result.Edits);
            if (result.Traits.Count > 0)
            {
                traits[key] = result.Traits;
            }
            if (result.Suppressed.Count > 0)
            {
                dismissed[key] = result.Suppressed;
            }
        }
        return new ReplayResult(edits, traits, [.. problems.Distinct(StringComparer.Ordinal)], dismissed, flags);
    }

    private static RuleFilter Forms(IReadOnlyList<FormKey> records) =>
        records.Count == 1 ? new FormIs(records[0]) : new AnyOf([.. records.Select(r => (RuleFilter)new FormIs(r))]);

    private static bool NamesFormsOnly(RuleFilter filter) => filter is FormIs || (filter is AnyOf any && any.Filters.All(f => f is FormIs));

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
