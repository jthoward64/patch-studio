// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>The changes a rule-line runtime layer makes, for <see cref="Contract.RuntimeLayerInfo.Changes"/>.</summary>
public static class RuleLayerChanges
{
    /// <param name="changesSlots">Whether an installed line adds or removes biped slots.</param>
    public static IReadOnlySet<Type> Of(bool changesSlots)
    {
        HashSet<Type> changes = [typeof(AddKeyword), typeof(RemoveKeyword), typeof(SetName), typeof(SetField)];
        if (changesSlots)
        {
            changes.UnionWith([typeof(AddBipedSlot), typeof(RemoveBipedSlot)]);
        }
        return changes;
    }
}
