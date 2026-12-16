// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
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
        var taken = new List<(string, IReadOnlyList<ProjectAction>)>();
        var kept = new List<RulesLayer>();
        foreach (var layer in project.Enabled(order))
        {
            if (layer.Run is null)
            {
                if (TraitGestures.TakeBack(layer.Rules, records, _ => true).ToList() is { Count: > 0 } actions)
                {
                    taken.Add((layer.Id, actions));
                }
            }
            else if (TraitGestures.TakeBack(layer.Rules, [.. records.Where(r => !layer.Mask.Contains(new MaskEntry(r)))], _ => true).Any())
            {
                kept.Add(layer);
            }
        }
        return new ClearedEdits(taken, kept);
    }
}
