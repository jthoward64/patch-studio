// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Everything the project does to records, taken back.</summary>
public static class ProjectEdits
{
    /// <returns>The records taken out of every enabled hand-made layer's rules that name them, and the generated layers whose rules still do; a rule
    /// over records it does not name is left be.</returns>
    /// <param name="project">The project.</param>
    /// <param name="order">The game's order of the project's sections.</param>
    /// <param name="records">The records.</param>
    public static ClearedEdits Clear(Project project, LayerOrder order, IReadOnlyList<FormKey> records)
    {
        ArgumentNullException.ThrowIfNull(project);
        return Clear(project, order, records, _ => true, _ => true);
    }

    /// <inheritdoc cref="Clear(Project, LayerOrder, IReadOnlyList{FormKey})"/>
    /// <param name="project">The project.</param>
    /// <param name="order">The game's order of the project's sections.</param>
    /// <param name="records">The records.</param>
    /// <param name="change">Whether the change is taken back; a rule's others stay on the records.</param>
    /// <param name="from">Whether the records are taken out of the rule.</param>
    internal static ClearedEdits Clear(Project project, LayerOrder order, IReadOnlyList<FormKey> records, Func<Change, bool> change, Func<Rule, bool> from)
    {
        var taken = new List<(string, IReadOnlyList<ProjectAction>)>();
        var kept = new List<RulesLayer>();
        foreach (var layer in project.Enabled(order))
        {
            List<Rule> rules = [.. layer.Rules.Where(from)];
            if (layer.TakesEdits)
            {
                if (TraitGestures.TakeBack(rules, records, change).ToList() is { Count: > 0 } actions)
                {
                    taken.Add((layer.Id, actions));
                }
            }
            else if (TraitGestures.TakeBack(rules, [.. records.Where(r => !layer.Mask.Contains(new MaskEntry(r)))], change).Any())
            {
                kept.Add(layer);
            }
        }
        return new ClearedEdits(taken, kept);
    }
}
