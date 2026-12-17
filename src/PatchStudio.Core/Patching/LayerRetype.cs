// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Layers given another target, what it cannot express split off into a layer of a target that can.</summary>
internal static class LayerRetype
{
    /// <param name="project">The project.</param>
    /// <param name="layers">The IDs of the layers to retype.</param>
    /// <param name="target">The new target's writer ID.</param>
    /// <param name="edits">The Edits of each layer, by layer ID.</param>
    /// <param name="writers">Every writer, most preferred first.</param>
    /// <param name="holds">Whether a writer can express an Edit.</param>
    /// <param name="active">The active layer's ID; null for none.</param>
    public static Project Retype(
        Project project, IReadOnlyCollection<string> layers, string target, ILookup<string, AppliedEdit> edits, IReadOnlyList<IWriter> writers, Func<IWriter, Edit, bool> holds, string? active)
    {
        var writer = writers.FirstOrDefault(w => w.Info.Id == target) ?? throw new ArgumentException($"No writer {target}", nameof(target));
        foreach (var id in layers)
        {
            var layer = project.Layers.First(l => l.Id == id);
            var byRule = edits[id].ToLookup(e => e.Origin.Own()!.Rule, ReferenceEqualityComparer.Instance);
            var (kept, moved, rest) = (new List<Rule>(), new List<Rule>(), new List<Edit>());
            foreach (var rule in layer.Rules)
            {
                var (stays, goes, going) = Split(rule, [.. byRule[rule]], e => holds(writer, e));
                kept.AddRange(stays);
                moved.AddRange(goes);
                rest.AddRange(going);
            }
            var created = writer.Info.CreatesRecords ? [] : layer.Created;
            project = project with { Layers = [.. project.Layers.Select(l => l.Id == id ? l with { Target = target, Rules = kept, Created = writer.Info.CreatesRecords ? l.Created : [] } : l)] };
            if (moved.Count == 0 && created.Count == 0)
            {
                continue;
            }
            var into = new[] { layer.Target }.Concat(writers.Select(w => w.Info.Id))
                .First(t => writers.FirstOrDefault(w => w.Info.Id == t) is { } w && (created.Count == 0 || w.Info.CreatesRecords) && rest.All(e => holds(w, e)));
            project = LayerOperations.Add(project, new RulesLayer(LayerOperations.NewId(project), layer.Name, into, moved, created), active);
        }
        return project;
    }

    // a rule whose Edits the writer all expresses stays whole; else its changes split by whether the writer expresses what each makes, with the
    // Edits of those that go
    private static (IReadOnlyList<Rule> Stays, IReadOnlyList<Rule> Goes, IEnumerable<Edit> Going) Split(Rule rule, List<AppliedEdit> edits, Func<Edit, bool> holds)
    {
        if (edits.All(e => holds(e.Edit)))
        {
            return ([rule], [], []);
        }
        var (stays, goes) = (new List<Change>(), new List<Change>());
        foreach (var change in rule.Changes)
        {
            (edits.Where(e => Of([change], e)).All(e => holds(e.Edit)) ? stays : goes).Add(change);
        }
        return (
            stays.Count == 0 ? [] : [rule with { Changes = stays }],
            goes.Count == 0 ? [] : [rule with { Changes = goes }],
            edits.Where(e => Of(goes, e)).Select(e => e.Edit));
    }

    // whether one of the changes makes the Edit: the change itself, or the Trait whose Edits it is
    private static bool Of(IEnumerable<Change> changes, AppliedEdit edit) => changes.Any(c => c switch
    {
        HasTrait has => edit.Origin.Own()?.Trait == has.Trait,
        _ => edit.Origin.Own() is { ByHand: true } && edit.Edit.Change == c,
    });
}
