// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Applies a Trait: the record gets the Edits its patcher expands the Trait to, with the other Traits in force on it.</summary>
/// <param name="Trait">The Trait's qualified name.</param>
/// <param name="Recipe">The Recipe whose suggestion applied it, if one did.</param>
/// <param name="Because">The installed rule that decided the Recipe's suggestion, if one did.</param>
/// <param name="Value">What an <see cref="IValueTrait"/> is set to; null for any other Trait.</param>
public sealed record HasTrait(string Trait, string? Recipe = null, RuleReason? Because = null, TraitValue? Value = null) : Change;

/// <summary>Takes a Trait an earlier rule applied off the record.</summary>
/// <param name="Trait">The Trait's qualified name.</param>
public sealed record NotTrait(string Trait) : Change;
