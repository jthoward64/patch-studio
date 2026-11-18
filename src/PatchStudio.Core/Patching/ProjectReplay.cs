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
        var traits = new Dictionary<FormKey, Dictionary<string, string?>>();
        var rules = new List<Rule>();
        var dismissed = new Dictionary<FormKey, HashSet<string>>();
        var problems = new List<string>();
        var flags = new Dictionary<FormKey, FlagKind>();
        foreach (var action in actions)
        {
            switch (action)
            {
                case ApplyTrait apply:
                    foreach (var record in apply.Records)
                    {
                        Apply(traits, sessions, record, apply.Trait, apply.Recipe);
                    }
                    break;
                case RemoveTrait remove:
                    foreach (var record in remove.Records)
                    {
                        traits.GetValueOrDefault(record)?.Remove(remove.Trait);
                    }
                    break;
                case ApplyRecipe recipe:
                    if (sessions.FindRecipe(recipe.Recipe) is not { } found)
                    {
                        problems.Add($"Recipe {recipe.Recipe} is not installed");
                        break;
                    }
                    foreach (var record in recipe.Records)
                    {
                        if (records(record) is { } context)
                        {
                            // a Recipe may suggest Traits of patchers that are not installed
                            var skip = dismissed.GetValueOrDefault(record) ?? [];
                            foreach (var trait in found.Recipe.Suggest(context, skip).Select(s => s.Trait).Where(t => sessions.FindTrait(t) is not null))
                            {
                                Apply(traits, sessions, record, trait, recipe.Recipe);
                            }
                        }
                    }
                    break;
                case AddRule add:
                    rules.Add(add.Rule);
                    break;
                case RemoveRule remove:
                    rules.Remove(remove.Rule);
                    break;
                case CreateRecord:
                    break;
                case DismissSuggestion dismiss:
                    foreach (var record in dismiss.Records)
                    {
                        if (!dismissed.TryGetValue(record, out var set))
                        {
                            dismissed[record] = set = [with(StringComparer.Ordinal)];
                        }
                        set.Add(dismiss.Trait);
                    }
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

        var edits = new List<AppliedEdit>();
        foreach (var (record, applied) in traits)
        {
            var context = records(record);
            if (context is null && applied.Count > 0)
            {
                problems.Add($"Record {record} is no longer in the modlist");
                continue;
            }
            var installed = new List<SessionTrait>();
            foreach (var name in applied.Keys)
            {
                if (sessions.FindTrait(name) is { } trait)
                {
                    installed.Add(trait);
                }
                else
                {
                    problems.Add($"Trait {name} is not installed");
                }
            }
            edits.AddRange(sessions.Expand(context!, installed).Select(e => new AppliedEdit(e.Edit, new TraitOrigin(e.Trait.QualifiedName, applied[e.Trait.QualifiedName]))));
        }
        foreach (var rule in rules)
        {
            edits.AddRange(Expand(rule, records, modlist, ofType, problems));
        }
        return new ReplayResult(
            edits,
            traits.Where(t => t.Value.Count > 0).ToDictionary(t => t.Key, t => (IReadOnlyDictionary<string, string?>)t.Value),
            [.. problems.Distinct(StringComparer.Ordinal)],
            dismissed.ToDictionary(d => d.Key, d => (IReadOnlySet<string>)d.Value),
            flags);
    }

    // a rule applies to the records its filter is limited to, by form, else by record type, where the filter matches each
    private static IEnumerable<AppliedEdit> Expand(
        Rule rule, Func<FormKey, IRecordContext?> records, IModlistContext? modlist, Func<string, IEnumerable<IRecordContext>>? ofType, List<string> problems)
    {
        IEnumerable<IRecordContext> candidates;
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
            candidates = found;
        }
        else if (RuleScope.RecordTypes(rule.Filter) is { } types && ofType is not null)
        {
            candidates = types.SelectMany(ofType);
        }
        else
        {
            problems.Add("A rule names no records or record types to apply to, so it is left out");
            return [];
        }
        var origin = new ManualOrigin(rule);
        var matches = rule.Filter.Compile(modlist!);
        return [.. candidates.Where(c => matches(c as EffectiveContext ?? new EffectiveContext(c, modlist!)) == true)
            .SelectMany(c => rule.Changes.Select(change => new AppliedEdit(new Edit(c.FormKey, change), origin)))];
    }

    // applying a Trait takes off the others in its exclusive group
    private static void Apply(Dictionary<FormKey, Dictionary<string, string?>> traits, PatcherSessions sessions, FormKey record, string trait, string? recipe)
    {
        if (!traits.TryGetValue(record, out var applied))
        {
            traits[record] = applied = [with(StringComparer.Ordinal)];
        }
        if (sessions.FindTrait(trait)?.Trait.Info.ExclusiveGroup is { } group)
        {
            foreach (var other in applied.Keys.Where(t => t != trait && sessions.FindTrait(t)?.Trait.Info.ExclusiveGroup == group).ToList())
            {
                applied.Remove(other);
            }
        }
        applied[trait] = recipe;
    }
}
