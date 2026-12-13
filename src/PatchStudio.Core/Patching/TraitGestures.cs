// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Records the Traits panel's gestures as the project's own rules.</summary>
/// <remarks>
/// Taking a Trait off a record a rule names takes the record out of that rule, and applying one takes it out of a rule taking
/// the Trait off, where the rule names few records; a rule is added for records still not as asked, such as those a filtered rule or one naming
/// many records covers.
/// </remarks>
public static class TraitGestures
{
    // the most records a rule names for a gesture to take records out of it rather than override it for them
    internal const int Few = 16;

    /// <param name="step">The actions one command records, gestures among them.</param>
    /// <param name="done">The project's actions before the step.</param>
    /// <param name="rules">The rules <paramref name="done"/> leaves, in order, as its replay has them.</param>
    /// <param name="replay">Replays actions for the given records only.</param>
    /// <param name="progress">Told the share of the step's actions resolved.</param>
    /// <param name="given">
    /// The keywords of a Trait that records still carry once the actions apply, such as those their plugin gives; each is taken off them as the Trait is.
    /// Null to take off only what the project's rules give.
    /// </param>
    /// <returns>The step with each gesture replaced by rule actions.</returns>
    public static IReadOnlyList<ProjectAction> Resolve(
        IReadOnlyList<ProjectAction> step, IReadOnlyList<ProjectAction> done, IReadOnlyList<Rule> rules,
        Func<IReadOnlyList<ProjectAction>, IReadOnlySet<FormKey>, ReplayResult> replay, IProgress<double>? progress = null,
        Func<string, IReadOnlyList<FormKey>, IReadOnlyList<ProjectAction>, IReadOnlyList<(KeywordRef Keyword, FormKey Record)>>? given = null)
    {
        var resolved = new List<ProjectAction>();
        // the project's actions and those resolved so far, handed to each replay without a copy
        var actions = new List<ProjectAction>(done);
        for (var i = 0; i < step.Count; i++)
        {
            progress?.Report((double)i / step.Count);
            switch (step[i])
            {
                case ApplyTrait apply:
                    Set(apply.Trait, apply.Records, on: true, apply.Recipe);
                    break;
                case RemoveTrait remove:
                    Set(remove.Trait, remove.Records, on: false, null);
                    break;
                case RestoreKeyword restore:
                    foreach (var taken in TakeBack(Live(), restore.Records, c => c is RemoveKeyword removed && removed.Keyword == restore.Keyword).ToList())
                    {
                        Resolved(taken);
                    }
                    break;
                case DismissSuggestion dismiss:
                    Resolved(new AddRule(new Rule(FormSets.Filter(dismiss.Records), [new SuppressSuggestion(dismiss.Trait)])));
                    break;
                default:
                    Resolved(step[i]);
                    break;
            }
        }
        return resolved;

        void Set(string trait, IReadOnlyList<FormKey> records, bool on, string? recipe)
        {
            if (records.Count == 0)
            {
                return;
            }
            // a rule naming many records keeps them, an override for these following it, so one record's change does not copy the whole rule
            foreach (var taken in TakeBack([.. Live().Where(r => FormSets.Named(r.Filter)?.Forms is not { Count: > Few })], records, c => on ? c is NotTrait not && not.Trait == trait : c is HasTrait has && has.Trait == trait).ToList())
            {
                Resolved(taken);
            }
            var after = replay(actions, records.ToHashSet());
            var left = records.Where(r => (after.Traits.GetValueOrDefault(r)?.ContainsKey(trait) ?? false) != on).ToList();
            if (left.Count > 0)
            {
                Resolved(new AddRule(new Rule(FormSets.Filter(left), [on ? new HasTrait(trait, recipe) : new NotTrait(trait)])));
            }
            foreach (var kept in on ? [] : (given?.Invoke(trait, records, actions) ?? []).GroupBy(k => k.Keyword))
            {
                Resolved(new AddRule(new Rule(FormSets.Filter([.. kept.Select(k => k.Record)]), [new RemoveKeyword(kept.Key)])));
            }
        }

        // those rules with the actions resolved so far, which leave them in the same order as after the project's own
        IReadOnlyList<Rule> Live() => resolved.Count == 0 ? rules : ProjectReplay.Rules([.. rules.Select(r => new AddRule(r)), .. resolved]);

        void Resolved(ProjectAction action)
        {
            resolved.Add(action);
            actions.Add(action);
        }
    }

    // takes the records out of every rule naming them that makes the change, keeping the rule's other changes on them
    internal static IEnumerable<ProjectAction> TakeBack(IReadOnlyList<Rule> rules, IReadOnlyList<FormKey> records, Func<Change, bool> change)
    {
        var taking = records.ToHashSet();
        foreach (var rule in rules)
        {
            if (!rule.Changes.Any(change) || FormSets.Named(rule.Filter) is not var (forms, naming) || !forms.Any(taking.Contains))
            {
                continue;
            }
            var kept = forms.Where(f => !taking.Contains(f)).ToList();
            var taken = forms.Where(taking.Contains).ToList();
            var others = rule.Changes.Where(c => !change(c)).ToList();
            List<Rule> instead =
            [
                .. kept.Count > 0 ? [rule with { Filter = naming(kept) }] : Array.Empty<Rule>(),
                .. others.Count > 0 ? [rule with { Filter = naming(taken), Changes = others }] : Array.Empty<Rule>(),
            ];
            yield return instead.Count == 0 ? new RemoveRule(rule) : new ReplaceRule(rule, instead);
        }
    }
}
