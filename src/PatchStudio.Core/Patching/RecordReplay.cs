// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Runs the steps that may apply to one record in order, each filter seeing the record as the steps before it leave it.</summary>
internal sealed class RecordReplay(IRecordContext record, PatcherSessions sessions, IModlistContext modlist, LayerMasks masks)
{
    // runtime: the step's layer when a framework applies it in game, null when a plugin holds it
    private readonly List<(int Position, AppliedEdit Edit, RuleLayer? Runtime, ReplayStep Step)> _changes = [];
    // a Trait whose patcher is not installed stays in force by name, expanding to nothing
    private readonly List<InForce> _traits = [];
    private readonly List<ReplayStep> _applied = [];
    private readonly List<LayerOp> _ops = [];
    private readonly List<Problem> _problems = [];
    private readonly List<(string? Lower, string? Upper)> _crossings = [];

    // the record as the steps so far leave it, built when a filter first needs it and again after the Traits in force change
    private EffectiveContext? _view;

    /// <summary>Whether the step's filter matches the record as the steps run so far leave it.</summary>
    public bool Matches(ReplayStep step) => step.Match is not { } match || match(View()) == true;

    /// <summary>Applies the step when it matches.</summary>
    /// <param name="step">The step.</param>
    /// <param name="position">Its position, after those of the steps run before it.</param>
    public void Run(ReplayStep step, int position)
    {
        if (!Matches(step) || masks.For(step.Layer?.Id, record.FormKey) is { Whole: true })
        {
            return;
        }
        _applied.Add(step);
        var mask = masks.For(step.Layer?.Id, record.FormKey);
        if (step.Layer is { } masking && mask is not null)
        {
            _ops.Add(new LayerOp(masking.Id, null, mask.Parts));
        }
        foreach (var change in step.Rule.Changes.Where(c => mask?.Leaves(c) != true))
        {
            Apply(change, step, position);
            if (step.Layer is { } layer)
            {
                _ops.Add(new LayerOp(layer.Id, change, null));
            }
        }
    }

    /// <summary>What the steps run did; null when none applied.</summary>
    /// <param name="order">Where the record sits among the others, given the first step that applied.</param>
    public RecordOutcome? Outcome(Func<ReplayStep, RecordOrder> order)
    {
        if (_applied.Count == 0)
        {
            return null;
        }
        var edits = Edits(_problems);
        return new RecordOutcome(
            record, order(_applied[0]), [.. edits.Where(e => e.Runtime is null).Select(e => e.Edit)], _traits.ToDictionary(t => t.Name, t => t.Recipe, StringComparer.Ordinal),
            [.. edits.Where(e => e.Runtime is not null).Select(e => (e.Runtime!, e.Edit))], _applied, _problems)
        {
            EditSteps = [.. edits.Where(e => e.Runtime is null).Select(e => e.Step)],
            WrittenSteps = [.. edits.Where(e => e.Runtime is not null).Select(e => e.Step)],
            Ops = _ops,
            TraitLayers = _traits.Count == 0 ? NoLayers : _traits.ToDictionary(t => t.Name, t => t.Layer, StringComparer.Ordinal),
            TraitValues = _traits.Any(t => t.Value is not null)
                ? _traits.Where(t => t.Value is not null).ToDictionary(t => t.Name, t => t.Value!, StringComparer.Ordinal) : NoValues,
            Crossings = Crossings(),
        };
    }

    private void Apply(Change change, ReplayStep step, int position)
    {
        switch (change)
        {
            case HasTrait has:
                var trait = sessions.FindTrait(has.Trait);
                if (trait is null)
                {
                    _problems.Add(new TraitMissing(has.Trait));
                }
                Assert(has, trait, step, position);
                break;
            case NotTrait not:
                if (Displace(t => t.Name == not.Trait, step.Layer?.Id) > 0)
                {
                    _view = null;
                }
                break;
            default:
                _changes.Add((position, new AppliedEdit(new Edit(record.FormKey, change), new ProjectOrigin(step.Rule, Layer: step.Layer?.Id)), Runtime(step), step));
                // a framework applies its Edits in game after every plugin's, so the steps' filters do not see them
                if (Runtime(step) is null)
                {
                    _view?.Apply(change);
                }
                break;
        }
    }

    // applying a Trait takes off the others in its exclusive group, and asserting it again moves it to this position
    private void Assert(HasTrait has, SessionTrait? trait, ReplayStep step, int position)
    {
        var name = has.Trait;
        var group = trait?.Trait.Info.ExclusiveGroup;
        Displace(t => t.Name == name || (group is not null && t.Trait?.Trait.Info.ExclusiveGroup == group), step.Layer?.Id);
        _traits.Add(new InForce(name, trait?.With(has.Value), has.Recipe, has.Value, step, position, Runtime(step), step.Layer?.Id));
        _view = null;
    }

    // takes Traits out of force, noting those another layer's step takes out
    private int Displace(Predicate<InForce> taken, string? layer)
    {
        _crossings.AddRange(_traits.Where(t => taken(t) && t.Layer != layer).Select(t => (t.Layer, layer)));
        return _traits.RemoveAll(taken);
    }

    // the layers a cut between which leaves the Traits in force below it other than this outcome's own: one whose Traits a later one took out, and
    // two whose Traits of one patcher expand together
    private List<(string? Lower, string? Upper)> Crossings()
    {
        List<(string? Lower, string? Upper)> crossings = [.. _crossings];
        foreach (var group in _traits.Where(t => t.Trait is { } trait && sessions.ExpandsTogether(trait.Patcher.Id)).GroupBy(t => t.Trait!.Patcher.Id, StringComparer.Ordinal))
        {
            List<string?> layers = [.. group.Select(t => t.Layer).Distinct()];
            crossings.AddRange(layers.SelectMany((lower, i) => layers.Skip(i + 1).Select(upper => (lower, upper))));
        }
        return crossings;
    }

    private static readonly IReadOnlyDictionary<string, string?> NoLayers = new Dictionary<string, string?>();

    private static readonly IReadOnlyDictionary<string, TraitValue> NoValues = new Dictionary<string, TraitValue>();

    private RuleLayer? Runtime(ReplayStep step) => step.Layer is { Framework: { } framework } layer && sessions.AppliesAtRuntime(framework) ? layer : null;

    private EffectiveContext View() => _view ??= EffectiveContext.Of(record, Edits([]).Where(e => e.Runtime is null).Select(e => e.Edit.Edit), modlist);

    // each Trait's Edits sit at the position of the step that last applied it, before that step's other changes
    private List<(AppliedEdit Edit, RuleLayer? Runtime, ReplayStep Step)> Edits(List<Problem> failed)
    {
        var installed = _traits.Where(t => t.Trait is not null).ToList();
        if (installed.Count == 0)
        {
            return [.. _changes.Select(c => (c.Edit, c.Runtime, c.Step))];
        }
        var placed = installed.ToDictionary(t => t.Name, t => t, StringComparer.Ordinal);
        var (edits, problems) = sessions.Expand(record, installed.Select(t => t.Trait!));
        failed.AddRange(problems);
        var expanded = edits.Where(e => masks.For(placed[e.Trait.QualifiedName].Layer, record.FormKey)?.Leaves(e.Edit.Change) != true)
            .Select(e => placed[e.Trait.QualifiedName] is var by
                ? (by.Position, Kind: 0, Edit: new AppliedEdit(e.Edit, new ProjectOrigin(by.Step.Rule, e.Trait.QualifiedName, by.Recipe, by.Layer)), by.Runtime, by.Step)
                : default);
        return [.. expanded.Concat(_changes.Select(c => (c.Position, Kind: 1, c.Edit, c.Runtime, c.Step))).OrderBy(e => e.Position).ThenBy(e => e.Kind).Select(e => (e.Edit, e.Runtime, e.Step))];
    }

    private readonly record struct InForce(string Name, SessionTrait? Trait, string? Recipe, TraitValue? Value, ReplayStep Step, int Position, RuleLayer? Runtime, string? Layer);
}
