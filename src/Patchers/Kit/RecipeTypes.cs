// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>The shared Recipe types, worded once for every patcher.</summary>
public static class RecipeTypes
{
    /// <summary>What an armor's meshes cover, measured.</summary>
    public static RecipeType Coverage { get; } = new(RecipeType.Coverage, Strings.TypeCoverage, Strings.TypeCoverageDescription);

    /// <summary>Tags or categories that sort items in the inventory.</summary>
    public static RecipeType ItemSorting { get; } = new(RecipeType.ItemSorting, Strings.TypeItemSorting, Strings.TypeItemSortingDescription);

    /// <summary>Crafting recipes moved to other workbenches.</summary>
    public static RecipeType MoveRecipes { get; } = new(RecipeType.MoveRecipes, Strings.TypeMoveRecipes, Strings.TypeMoveRecipesDescription);
}
