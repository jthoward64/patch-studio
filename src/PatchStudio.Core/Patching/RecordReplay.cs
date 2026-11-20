// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Patching;

/// <summary>Runs the steps that may apply to one record in order, each filter seeing the record as the steps before it leave it.</summary>
internal sealed class RecordReplay(IRecordContext record, PatcherSessions sessions, IModlistContext modlist)
{
    private readonly List<(int Position, AppliedEdit Edit)> _changes = [];
    // a Trait whose patcher is not installed stays in force by name, expanding to nothing
    private readonly List<(string Name, SessionTrait? Trait, string? Recipe, Rule Rule, int Position)> _traits = [];
    private readonly HashSet<string> _suppressed = [with(StringComparer.Ordinal)];
    private readonly List<ReplayStep> _applied = [];
    private readonly List<Problem> _problems = [];

    // the record as the steps so far leave it, built when a filter first needs it and again after the Traits in force change
    private EffectiveContext? _view;

    /// <summary>Whether the step's filter matches the record as the steps run so far leave it.</summary>
    public bool Matches(ReplayStep step) => step.Match is not { } match || match(View()) == true;

    /// <summary>Applies the step when it matches.</summary>
    /// <param name="step">The step.</param>
    /// <param name="position">Its position, after those of the steps run before it.</param>
    public void Run(ReplayStep step, int position)
    {
        if (!Matches(step))
        {
            return;
        }
        _applied.Add(step);
        foreach (var change in step.Rule.Changes)
        {
            Apply(change, step.Rule, position);
        }
    }

    /// <summary>What the steps run did; null when none applied.</summary>
    /// <param name="order">Where the record sits among the others, given the first step that applied.</param>
    public RecordOutcome? Outcome(Func<ReplayStep, RecordOrder> order) => _applied.Count == 0
        ? null
        : new RecordOutcome(
            record, order(_applied[0]), Edits(), _traits.ToDictionary(t => t.Name, t => t.Recipe, StringComparer.Ordinal), _suppressed, _applied, _problems);

    private void Apply(Change change, Rule rule, int position)
    {
        switch (change)
        {
            case HasTrait has:
                var trait = sessions.FindTrait(has.Trait);
                if (trait is null)
                {
                    _problems.Add(new TraitMissing(has.Trait));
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
