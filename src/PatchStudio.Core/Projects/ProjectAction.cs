// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Projects;

/// <summary>Something the user did; a project stores these, never the Edits they expand to.</summary>
public closed record ProjectAction;

/// <param name="Trait">The Trait's qualified name.</param>
/// <param name="Records">The records it was applied to.</param>
public sealed record ApplyTrait(string Trait, IReadOnlyList<FormKey> Records) : ProjectAction;

/// <param name="Trait">The Trait's qualified name.</param>
/// <param name="Records">The records it was taken off.</param>
public sealed record RemoveTrait(string Trait, IReadOnlyList<FormKey> Records) : ProjectAction;

/// <param name="Recipe">The Recipe's qualified name.</param>
/// <param name="Records">The records it was applied to.</param>
public sealed record ApplyRecipe(string Recipe, IReadOnlyList<FormKey> Records) : ProjectAction;

/// <param name="Edit">An Edit the user made directly.</param>
public sealed record AddManualEdit(Edit Edit) : ProjectAction;

/// <param name="Edit">A manual Edit taken back.</param>
public sealed record RemoveManualEdit(Edit Edit) : ProjectAction;
