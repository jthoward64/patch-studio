// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>Recipes of a run type ticked or unticked together: one Recipe, or every Recipe of a patcher.</summary>
/// <param name="Label">What the user sees.</param>
/// <param name="Detail">Where it comes from or what it does; null for nothing more.</param>
/// <param name="Recipes">The Recipes.</param>
/// <param name="Ticked">Whether it starts ticked.</param>
public sealed record RecipePick(string Label, string? Detail, IReadOnlyList<SessionRecipe> Recipes, bool Ticked = true);
