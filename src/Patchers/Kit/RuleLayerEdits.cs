// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>The Edits a rule-line runtime layer makes, for <see cref="Contract.RuntimeLayerInfo.Edits"/>.</summary>
public static class RuleLayerEdits
{
    /// <param name="changesSlots">Whether an installed line adds or removes biped slots.</param>
    public static IReadOnlySet<Type> Of(bool changesSlots)
    {
        HashSet<Type> edits = [typeof(AddKeyword), typeof(RemoveKeyword), typeof(SetName), typeof(SetField)];
        if (changesSlots)
        {
            edits.UnionWith([typeof(AddBipedSlot), typeof(RemoveBipedSlot)]);
        }
        return edits;
    }
}
