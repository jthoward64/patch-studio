// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Presets;

/// <summary>What setting groups to states does to the selected records.</summary>
public static class PresetActions
{
    /// <returns>
    /// For each group set, its state's Traits applied where not every record has them, and the group's other Traits taken off where the project applied
    /// them; a Trait not installed or not applying to the records is passed over, and one the load order gives cannot be taken off. A group or state the
    /// catalogue lacks is passed over.
    /// </returns>
    /// <param name="catalog">The groups and their states.</param>
    /// <param name="settings">The state for each group set, by group ID.</param>
    /// <param name="states">The records' Trait states, by qualified name.</param>
    public static IReadOnlyList<ProjectAction> For(PresetCatalog catalog, IReadOnlyDictionary<string, string> settings, IReadOnlyDictionary<string, TraitState> states)
    {
        List<ProjectAction> actions = [];
        foreach (var (groupId, stateId) in settings)
        {
            if (catalog.Group(groupId) is not { } group)
            {
                continue;
            }
            var target = stateId == PresetGroup.None ? [] : group.States.FirstOrDefault(s => s.Id == stateId)?.Traits;
            if (target is null)
            {
                continue;
            }
            var kept = target.ToHashSet(StringComparer.Ordinal);
            actions.AddRange(group.Traits.Where(t => !kept.Contains(t)).Select(states.GetValueOrDefault).OfType<TraitState>()
                .Where(s => s.Applied > 0).Select(s => new RemoveTrait(s.Trait.QualifiedName, s.Records)));
            actions.AddRange(target.Select(states.GetValueOrDefault).OfType<TraitState>()
                .Where(s => !s.PresentOnAll).Select(s => new ApplyTrait(s.Trait.QualifiedName, s.Records)));
        }
        return actions;
    }
}
