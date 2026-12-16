// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>The installed rule that decided a Recipe's suggestion the project applied.</summary>
/// <param name="Because">The rule line and its reason.</param>
/// <param name="Mod">The mod that installs the rule's file; null when no mod does.</param>
public sealed record AppliedRule(RuleReason Because, string? Mod)
{
    /// <summary>The installed rule a project rule applying the Trait records; null when it records none.</summary>
    public static RuleReason? Of(Contract.Rules.Rule rule, string trait) =>
        rule.Changes.OfType<HasTrait>().FirstOrDefault(h => h.Trait == trait)?.Because;
}
