// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>What produced an Edit.</summary>
public closed record EditOrigin;

/// <summary>The user made the Edit directly.</summary>
public sealed record ManualOrigin : EditOrigin;

/// <param name="Trait">The Trait's qualified name.</param>
/// <param name="Recipe">The Recipe that applied the Trait, if one did.</param>
public sealed record TraitOrigin(string Trait, string? Recipe = null) : EditOrigin;

/// <summary>A runtime framework makes the Edit in game.</summary>
/// <param name="Framework">The framework's name.</param>
/// <param name="Rule">The installed rule that decides it.</param>
/// <param name="Mod">The mod that installs the rule's file; null when no mod does, such as a file in the game folder.</param>
public sealed record RuntimeOrigin(string Framework, Contract.RuleSource Rule, string? Mod) : EditOrigin;

/// <param name="Edit">The Edit.</param>
/// <param name="Origin">What produced it.</param>
public sealed record AppliedEdit(Contract.Edits.Edit Edit, EditOrigin Origin);
