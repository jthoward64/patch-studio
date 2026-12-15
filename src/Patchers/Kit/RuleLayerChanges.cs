// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>The changes a rule-line runtime layer makes, for <see cref="Contract.RuntimeLayerInfo.Changes"/>.</summary>
public static class RuleLayerChanges
{
    /// <summary>Keywords and fields, and names and biped slots where an installed rule changes them.</summary>
    /// <param name="rules">The installed rules.</param>
    public static IReadOnlySet<Type> Of(IEnumerable<Rule> rules)
    {
        HashSet<Type> changes = [typeof(AddKeyword), typeof(RemoveKeyword), typeof(SetField)];
        List<Change> made = [.. rules.SelectMany(r => r.Changes)];
        if (made.Any(c => c is SetName))
        {
            changes.Add(typeof(SetName));
        }
        if (made.Any(c => c is AddBipedSlot or RemoveBipedSlot))
        {
            changes.UnionWith([typeof(AddBipedSlot), typeof(RemoveBipedSlot)]);
        }
        return changes;
    }
}
