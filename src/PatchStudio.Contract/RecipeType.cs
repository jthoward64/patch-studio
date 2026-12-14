// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A kind of Recipe run the user picks, grouping Recipes from any patcher that do one job.</summary>
/// <remarks>Recipes of several patchers sharing an <paramref name="Id"/> are one type, shown with the first one's text.</remarks>
/// <param name="Id">One of the shared ids here, or one a patcher mints, such as <c>patcherId:name</c>.</param>
/// <param name="DisplayName">What the user sees.</param>
/// <param name="Description">What a run of it does.</param>
public sealed record RecipeType(string Id, string DisplayName, string? Description = null)
{
    /// <summary>What an armor's meshes cover, measured.</summary>
    public const string Coverage = "coverage";

    /// <summary>Tags or categories that sort items in the inventory.</summary>
    public const string ItemSorting = "item-sorting";

    /// <summary>Crafting recipes moved to other workbenches.</summary>
    public const string MoveRecipes = "move-recipes";
}
