// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Tests.Support;

public static class RecipeAsks
{
    // for Recipes that read no record but the one asked about
    private static readonly TestModlist Nothing = new(Mutagen.Bethesda.GameRelease.SkyrimSE);

    /// <summary>A run the user starts, reading no other record, with the Traits dismissed.</summary>
    public static RecipeAsk Run(params string[] dismissed) => Run(Nothing, dismissed);

    /// <summary>Always-on suggestions, reading no other record, with the Traits dismissed.</summary>
    public static RecipeAsk Shown(params string[] dismissed) => Shown(Nothing, dismissed);

    /// <summary>A run the user starts reading the modlist given, with the Traits dismissed.</summary>
    public static RecipeAsk Run(IModlistContext modlist, params string[] dismissed) => new(modlist, dismissed.ToHashSet(), Running: true);

    /// <summary>Always-on suggestions reading the modlist given, with the Traits dismissed.</summary>
    public static RecipeAsk Shown(IModlistContext modlist, params string[] dismissed) => new(modlist, dismissed.ToHashSet());
}
