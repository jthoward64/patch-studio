// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Applies a Trait: the record gets the Edits its patcher expands the Trait to, with the other Traits in force on it.</summary>
/// <param name="Trait">The Trait's qualified name.</param>
/// <param name="Recipe">The Recipe whose suggestion applied it, if one did.</param>
public sealed record HasTrait(string Trait, string? Recipe = null) : Change;

/// <summary>Takes a Trait an earlier rule applied off the record.</summary>
/// <param name="Trait">The Trait's qualified name.</param>
public sealed record NotTrait(string Trait) : Change;

/// <summary>Stops Recipes suggesting a Trait for the record, leaving the record itself as it is.</summary>
/// <param name="Trait">The Trait's qualified name.</param>
public sealed record SuppressSuggestion(string Trait) : Change;
