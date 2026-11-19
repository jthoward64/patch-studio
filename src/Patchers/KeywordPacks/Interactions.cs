// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>Keywords that pick the animation for harvesting a plant, praying at a shrine or using an ingredient.</summary>
internal static class Interactions
{
    private static readonly IReadOnlySet<string> Flora = new HashSet<string> { "Flora" };

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new("Dynamic Looting and Harvesting", "LA_", Flora, Plugins: Plugins.Of("LootingAnimations.esp"), Group: "DLH"),
        new("First Person Interactions", "FP_", new HashSet<string> { "Activator" }, Only: new HashSet<string> { "FP_Shrine" }, Plugins: Plugins.Of("FirstPersonInteractions.esp"), Group: "FPI"),
        new("First Person Interactions", "FP_", Flora, Group: "FPI", Created: new HashSet<string> { "FP_HarvestFirewood" }, CreatedBy: "FirstPersonInteractions.esp"),
        // its script takes the first of these an ingredient carries
        new("Immersive Interactions", "AR_", new HashSet<string> { "Ingredient" }, ExclusiveGroup: "AR_Ingredient", Group: "II",
            Created: new HashSet<string> { "AR_IngredientSmall", "AR_IngredientBowl", "AR_IngredientBig" }, CreatedBy: "ImmersiveInteractions.esp"),
    ];
}
