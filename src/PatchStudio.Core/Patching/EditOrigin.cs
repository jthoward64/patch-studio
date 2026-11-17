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

/// <param name="Edit">The Edit.</param>
/// <param name="Origin">What produced it.</param>
public sealed record AppliedEdit(Contract.Edits.Edit Edit, EditOrigin Origin);
