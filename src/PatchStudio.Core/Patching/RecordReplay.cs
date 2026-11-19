// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Patching;

/// <summary>One step of a project's ordered list: a rule, or a Recipe applying what it suggests.</summary>
/// <param name="Rule">The rule; for a Recipe, its records with no changes.</param>
/// <param name="Match">Its compiled filter; null when the filter only names forms, which every candidate matches.</param>
/// <param name="Recipe">The Recipe whose suggestions it applies, if it is one.</param>
internal sealed record ReplayStep(Rule Rule, RecordMatch? Match, SessionRecipe? Recipe = null);

/// <param name="Edits">The record's Edits in the order they apply.</param>
/// <param name="Traits">The Traits in force on it, each with the Recipe that applied it.</param>
/// <param name="Suppressed">The Traits Recipes no longer suggest for it.</param>
/// <param name="Filtered">The positions of the steps with a filter that matched it.</param>
internal sealed record RecordReplayResult(IReadOnlyList<AppliedEdit> Edits, IReadOnlyDictionary<string, string?> Traits, IReadOnlySet<string> Suppressed, IReadOnlyList<int> Filtered);

/// <summary>Runs the steps that may apply to one record in order, each filter seeing the record as the steps before it leave it.</summary>
internal sealed class RecordReplay(IRecordContext record, PatcherSessions sessions, IModlistContext modlist, ICollection<Problem> problems)
{
    private readonly List<(int Position, AppliedEdit Edit)> _changes = [];
    // a Trait whose patcher is not installed stays in force by name, expanding to nothing
    private readonly List<(string Name, SessionTrait? Trait, string? Recipe, Rule Rule, int Position)> _traits = [];
    private readonly HashSet<string> _suppressed = [with(StringComparer.Ordinal)];
    private readonly List<int> _filtered = [];

    // the record as the steps so far leave it, built when a filter first needs it and again after the Traits in force change
    private EffectiveContext? _view;

    /// <param name="steps">The project's steps.</param>
    /// <param name="indices">The positions of those that may apply to the record, ascending.</param>
    public RecordReplayResult Run(IReadOnlyList<ReplayStep> steps, IEnumerable<int> indices)
    {
        foreach (var position in indices)
        {
            var step = steps[position];
            if (step.Match is { } match)
            {
                if (match(View()) != true)
                {
                    continue;
                }
                _filtered.Add(position);
            }
            if (step.Recipe is { } recipe)
            {
                foreach (var suggestion in Untrusted.Try(() => recipe.Recipe.Suggest(record, _suppressed).ToList()) ?? [])
                {
                    // a Recipe may suggest Traits of patchers that are not installed
                    if (sessions.FindTrait(suggestion.Trait) is { } trait)
                    {
                        Assert(trait.QualifiedName, trait, recipe.QualifiedName, step.Rule, position);
                    }
                }
            }
            foreach (var change in step.Rule.Changes)
            {
                Apply(change, step.Rule, position);
            }
        }
        return new RecordReplayResult(
            Edits(),
            _traits.ToDictionary(t => t.Name, t => t.Recipe, StringComparer.Ordinal),
            _suppressed,
            _filtered);
    }

    private void Apply(Change change, Rule rule, int position)
    {
        switch (change)
        {
            case HasTrait has:
                var trait = sessions.FindTrait(has.Trait);
                if (trait is null)
                {
                    problems.Add(new TraitMissing(has.Trait));
                }
                Assert(has.Trait, trait, has.Recipe, rule, position);
                break;
            case NotTrait not:
                if (_traits.RemoveAll(t => t.Name == not.Trait) > 0)
                {
                    _view = null;
                }
                break;
            case SuppressSuggestion suppress:
                _suppressed.Add(suppress.Trait);
                break;
            default:
                _changes.Add((position, new AppliedEdit(new Edit(record.FormKey, change), new ProjectOrigin(rule))));
                _view?.Apply(change);
                break;
        }
    }

    // applying a Trait takes off the others in its exclusive group, and asserting it again moves it to this position
    private void Assert(string name, SessionTrait? trait, string? recipe, Rule rule, int position)
    {
        var group = trait?.Trait.Info.ExclusiveGroup;
        _traits.RemoveAll(t => t.Name == name || (group is not null && t.Trait?.Trait.Info.ExclusiveGroup == group));
        _traits.Add((name, trait, recipe, rule, position));
        _view = null;
    }

    private EffectiveContext View() => _view ??= EffectiveContext.Of(record, Edits().Select(e => e.Edit), modlist);

    // each Trait's Edits sit at the position of the step that last applied it, before that step's other changes
    private List<AppliedEdit> Edits()
    {
        var installed = _traits.Where(t => t.Trait is not null).ToList();
        if (installed.Count == 0)
        {
            return [.. _changes.Select(c => c.Edit)];
        }
        var placed = installed.ToDictionary(t => t.Name, t => t, StringComparer.Ordinal);
        var expanded = sessions.Expand(record, installed.Select(t => t.Trait!))
            .Select(e => (placed[e.Trait.QualifiedName].Position, Kind: 0, Edit: new AppliedEdit(e.Edit, new ProjectOrigin(placed[e.Trait.QualifiedName].Rule, e.Trait.QualifiedName, placed[e.Trait.QualifiedName].Recipe))));
        return [.. expanded.Concat(_changes.Select(c => (c.Position, Kind: 1, c.Edit))).OrderBy(e => e.Position).ThenBy(e => e.Kind).Select(e => e.Edit)];
    }
}
