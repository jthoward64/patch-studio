// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What each of a project's layers makes, as a replay of it gives it.</summary>
public static class LayerContent
{
    /// <summary>The Edits of each enabled layer's rules, by layer ID, whichever applies them.</summary>
    public static ILookup<string, AppliedEdit> EditsByLayer(Project project, ReplayResult replay)
    {
        var layerOf = new Dictionary<Rule, string>(ReferenceEqualityComparer.Instance);
        foreach (var layer in project.Enabled)
        {
            foreach (var rule in layer.Rules)
            {
                layerOf.TryAdd(rule, layer.Id);
            }
        }
        return replay.All.Where(e => e.Origin.Own() is { } own && layerOf.ContainsKey(own.Rule)).ToLookup(e => layerOf[e.Origin.Own()!.Rule]);
    }
}
