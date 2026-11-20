// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Tests.Support;

public static class RecipeAsks
{
    /// <summary>A run the user starts, with the Traits dismissed.</summary>
    public static RecipeAsk Run(params string[] dismissed) => new(dismissed.ToHashSet(), Running: true);

    /// <summary>Always-on suggestions with the Traits dismissed.</summary>
    public static RecipeAsk Shown(params string[] dismissed) => new(dismissed.ToHashSet());
}
