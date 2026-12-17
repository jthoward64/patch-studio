// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Tests.Support;

/// <summary>A patcher's mesh shape Recipe going by its rules alone, so rules are tested apart from the model learned over them.</summary>
public static class RecipeRules
{
    // the patcher's own copy of the kit's recipe, loaded in its context, so it is reached by its runtime type
    public static IRecipe RulesAlone(this IRecipe recipe) => (IRecipe)((dynamic)recipe).Rules();
}
